// Kéo co: luật chơi thuần C#, dùng chung cho Unity và server.
// Số người chẵn, chia ngẫu nhiên hai đội bằng nhau. Nhịp gõ nhanh dần; mỗi nhịp mỗi người bấm một lần, càng đúng nhịp kéo càng mạnh.
// Dây qua vạch, hoặc hết nhịp, thì đội bị kéo thua; chỉ người bấm kém nhất đội thua bị loại.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public enum TugPhase { Playing, Over }
    public enum TugGrade { None, Miss, Good, Perfect }

    [Serializable]
    public class TugConfig
    {
        public int ReadyMs = 3500;                              // từ lúc bắt đầu tới nhịp đầu tiên, để tìm ra mình ở đội nào
        public int FirstGapMs = 800, LastGapMs = 480, GapStepMs = 8;   // khoảng cách hai nhịp, mỗi nhịp ngắn đi một chút
        public int MaxBeats = 40;
        public int PerfectMs = 60, GoodMs = 130;                // lệch không quá chừng này; GoodMs phải nhỏ hơn nửa LastGapMs
        public int LateMs = 400;                                // chờ tin bấm tới trễ vì mạng chừng này rồi mới chốt nhịp
        public int ClockSlackMs = 150;                          // máy người chơi chạy sớm hơn đồng hồ ở đây được chừng này
        public double PerfectPull = 1, GoodPull = .6;
        public double Step = .3;                                // cả đội đúng hết, đội kia hụt hết thì dây đi chừng này; tới 1 là qua vạch
        public int MinPlayers = 2, MaxPlayers = 8;
    }

    public class TugState
    {
        public TugConfig Cfg;
        public List<PlayerInfo> Players;
        public int[] Team;                // 0 bên trái, 1 bên phải
        public TugPhase Phase = TugPhase.Playing;
        public double Rope;               // -1 là dây qua vạch đội trái (đội trái thắng), 1 là qua vạch đội phải
        public int Beat;                  // nhịp kế tiếp cần chốt
        public TugGrade[][] Grades;       // [nhịp][ghế]
        public double[] Score;            // tổng sức kéo của từng người
        public int[] Error;               // tổng độ lệch của các lần bấm trúng, để phân định khi bằng điểm
        public int WinTeam = -1, Out = -1;
        public int Count => Players.Count;
        public IEnumerable<int> Members(int team) => Enumerable.Range(0, Count).Where(i => Team[i] == team);
    }

    public static class TugRules
    {
        public static bool Fits(TugConfig cfg, int people) => people >= cfg.MinPlayers && people <= cfg.MaxPlayers && people % 2 == 0;

        public static TugState Create(IList<PlayerInfo> players, Func<double> rng, TugConfig cfg = null)
        {
            cfg = cfg ?? new TugConfig();
            int n = players.Count;
            if (!Fits(cfg, n)) throw new ArgumentException($"Kéo co cần số người chẵn, từ {cfg.MinPlayers} tới {cfg.MaxPlayers}");
            var order = Enumerable.Range(0, n).ToArray();
            for (int i = n - 1; i > 0; i--)
            {
                int k = Math.Min(i, (int)(rng() * (i + 1)));
                (order[i], order[k]) = (order[k], order[i]);
            }
            var team = new int[n];
            for (int i = 0; i < n; i++) team[order[i]] = i < n / 2 ? 0 : 1;
            return new TugState
            {
                Cfg = cfg, Players = new List<PlayerInfo>(players), Team = team, Score = new double[n], Error = new int[n],
                Grades = Enumerable.Range(0, cfg.MaxBeats).Select(_ => new TugGrade[n]).ToArray(),
            };
        }

        public static int GapMs(TugConfig c, int beat) => Math.Max(c.LastGapMs, c.FirstGapMs - c.GapStepMs * beat);

        /// <summary>Nhịp này gõ lúc nào, tính từ lúc bắt đầu màn.</summary>
        public static int BeatAt(TugConfig c, int beat)
        {
            int t = c.ReadyMs;
            for (int i = 0; i < beat; i++) t += GapMs(c, i);
            return t;
        }

        /// <summary>Bấm vào lúc này là bấm cho nhịp nào: nhịp gần nhất. Bấm quá sớm trước nhịp đầu thì -1, không tính.</summary>
        public static int NearestBeat(TugConfig c, int ms)
        {
            if (ms < c.ReadyMs - c.FirstGapMs / 2) return -1;
            int beat = 0, at = c.ReadyMs;
            while (beat < c.MaxBeats - 1 && ms > at + GapMs(c, beat) / 2) at += GapMs(c, beat++);
            return ms > at + c.LastGapMs / 2 && beat == c.MaxBeats - 1 ? -1 : beat;
        }

        public static TugGrade Grade(TugConfig c, int offsetMs)
        {
            int e = Math.Abs(offsetMs);
            return e <= c.PerfectMs ? TugGrade.Perfect : e <= c.GoodMs ? TugGrade.Good : TugGrade.Miss;
        }

        /// <summary>Mỗi người chỉ được một lần bấm cho mỗi nhịp, nên bấm loạn thì trượt chứ không trúng.</summary>
        public static bool CanHit(TugState s, int seat, int beat) =>
            s.Phase == TugPhase.Playing && seat >= 0 && seat < s.Count && beat >= s.Beat && beat < s.Cfg.MaxBeats && s.Grades[beat][seat] == TugGrade.None;

        public static TugGrade Hit(TugState s, int seat, int beat, int offsetMs)
        {
            if (!CanHit(s, seat, beat)) return TugGrade.None;
            var g = Grade(s.Cfg, offsetMs);
            s.Grades[beat][seat] = g;
            if (g == TugGrade.Miss) return g;
            s.Score[seat] += g == TugGrade.Perfect ? s.Cfg.PerfectPull : s.Cfg.GoodPull;
            s.Error[seat] += Math.Abs(offsetMs);
            return g;
        }

        /// <summary>Chốt một nhịp: ai chưa bấm là trượt, đội nào kéo mạnh hơn thì dây về phía đội đó.</summary>
        public static void CloseBeat(TugState s, Func<double> rng)
        {
            if (s.Phase != TugPhase.Playing) return;
            var g = s.Grades[s.Beat];
            for (int i = 0; i < s.Count; i++) if (g[i] == TugGrade.None) g[i] = TugGrade.Miss;
            double Pull(int team) => s.Members(team).Average(i => g[i] == TugGrade.Perfect ? s.Cfg.PerfectPull : g[i] == TugGrade.Good ? s.Cfg.GoodPull : 0);
            s.Rope = Math.Max(-1, Math.Min(1, s.Rope + (Pull(1) - Pull(0)) * s.Cfg.Step));
            s.Beat++;
            if (Math.Abs(s.Rope) > 1 - 1e-9 || s.Beat >= s.Cfg.MaxBeats) Finish(s, rng);
        }

        static void Finish(TugState s, Func<double> rng)
        {
            s.Phase = TugPhase.Over;
            double lead = s.Rope;
            if (Math.Abs(lead) < 1e-9) lead = -s.Members(1).Sum(i => s.Error[i]) + s.Members(0).Sum(i => s.Error[i]);   // dây đứng giữa: đội bấm sát nhịp hơn thắng
            if (Math.Abs(lead) < 1e-9) lead = rng() < .5 ? -1 : 1;
            s.WinTeam = lead < 0 ? 0 : 1;
            s.Out = Worst(s, 1 - s.WinTeam, rng);
        }

        /// <summary>Người kéo yếu nhất đội: ít điểm nhất, bằng điểm thì ai lệch nhịp nhiều hơn, vẫn bằng thì bốc thăm.</summary>
        static int Worst(TugState s, int team, Func<double> rng)
        {
            var all = s.Members(team).ToList();
            double low = all.Min(i => s.Score[i]);
            all.RemoveAll(i => s.Score[i] > low + 1e-9);
            int off = all.Max(i => s.Error[i]);
            all.RemoveAll(i => s.Error[i] < off);
            return all[Math.Min(all.Count - 1, (int)(rng() * all.Count))];
        }
    }

    /// <summary>Bot bấm lệch nhịp ngẫu nhiên quanh nhịp đúng, thỉnh thoảng bỏ nhịp.</summary>
    public static class TugBots
    {
        // theo mức 0 Chậm, 1 Vừa, 2 Nhanh (cùng thứ tự Bots.Levels)
        static readonly (int spread, double skip)[] Levels = { (125, .2), (100, .13), (80, .08) };
        public const int Skip = int.MinValue;

        /// <param name="hand">Bot này khéo hay vụng, 0..1, giữ nguyên cả màn.</param>
        public static int PlanOffset(int level, double hand, Func<double> rng)
        {
            var (spread, skip) = Levels[Math.Max(0, Math.Min(Levels.Length - 1, level))];
            if (rng() < skip) return Skip;
            double bell = (rng() + rng() + rng() + rng() - 2) * 1.73;   // gần phân bố chuẩn, độ lệch chuẩn 1
            double off = bell * spread * (1.25 - .5 * hand);
            return (int)Math.Max(-200, Math.Min(200, off));
        }
    }
}
