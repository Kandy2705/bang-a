// Đèn xanh đèn đỏ: luật chơi thuần C#, dùng chung cho Unity và server.
// Giữ nút để nhảy về đích. Đèn vàng báo trước một chút, dài ngắn thất thường; đèn đỏ mà còn nhảy thì về lại vạch xuất phát.
// Ai tới đích là an toàn, người cuối cùng còn trên đường bị loại. Quá giờ thì loại người xa đích nhất.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public enum LightPhase { Playing, Over }
    public enum LightColor { Red, Green, Yellow }

    [Serializable]
    public class LightConfig
    {
        public int ReadyMs = 2500;                       // từ lúc bắt đầu tới đèn xanh đầu tiên
        public int RunMs = 13000;                        // nhảy hết tốc độ từ vạch xuất phát tới đích mất chừng này
        public int RampMs = 500;                         // mới nhảy thì chậm, sau chừng này mới đạt hết tốc độ: nhấp nhả liên tục sẽ chậm
        public int GreenMinMs = 1500, GreenMaxMs = 4200;
        public int YellowMinMs = 350, YellowMaxMs = 1100;
        public int RedMinMs = 1300, RedMaxMs = 2600;
        public int GraceMs = 150;                        // đèn đỏ hiện lên chừng này mới bắt đầu bắt
        public int SlackMs = 250;                        // chờ tin thả nút tới trễ vì mạng chừng này
        public int LimitMs = 75000;                      // quá giờ này thì chốt màn
        public int MinPlayers = 2, MaxPlayers = 8;
    }

    public class LightState
    {
        public LightConfig Cfg;
        public List<PlayerInfo> Players;
        public LightPhase Phase = LightPhase.Playing;
        public LightColor Light = LightColor.Red;
        public long LightAt;              // đèn này bật lúc nào
        public double[] Pos;              // quãng đường đã chốt, 0 là vạch xuất phát, 1 là đích
        public long[] RunFrom;            // đang nhảy từ lúc nào, -1 là đang đứng
        public int[] Falls;               // số lần bị đưa về đầu
        public readonly List<int> Arrived = new List<int>();   // ai tới đích trước đứng trước
        public int Out = -1;
        public int Count => Players.Count;
        public bool Running(int seat) => RunFrom[seat] >= 0;
        public bool Racing(int seat) => seat >= 0 && seat < Count && Phase == LightPhase.Playing && !Arrived.Contains(seat);
    }

    public static class LightRules
    {
        public static LightState Create(IList<PlayerInfo> players, LightConfig cfg = null)
        {
            cfg = cfg ?? new LightConfig();
            int n = players.Count;
            if (n < cfg.MinPlayers || n > cfg.MaxPlayers) throw new ArgumentException($"Đèn xanh đèn đỏ cần từ {cfg.MinPlayers} tới {cfg.MaxPlayers} người");
            return new LightState { Cfg = cfg, Players = new List<PlayerInfo>(players), Pos = new double[n], Falls = new int[n], RunFrom = Enumerable.Repeat(-1L, n).ToArray() };
        }

        /// <summary>Nhảy liền một mạch chừng này lâu thì đi được bao xa (1 là cả đường đua).</summary>
        public static double Distance(LightConfig c, double ms)
        {
            if (ms <= 0) return 0;
            return (ms <= c.RampMs ? ms * ms / (2.0 * c.RampMs) : ms - c.RampMs / 2.0) / (c.RunMs - c.RampMs / 2.0);
        }

        /// <summary>Phải nhảy liền bao lâu mới đi được chừng này.</summary>
        public static double TimeFor(LightConfig c, double distance)
        {
            double d = distance * (c.RunMs - c.RampMs / 2.0);
            return d <= 0 ? 0 : d <= c.RampMs / 2.0 ? Math.Sqrt(2.0 * c.RampMs * d) : d + c.RampMs / 2.0;
        }

        public static double PosAt(LightState s, int seat, long now) => s.Running(seat) ? Math.Min(1, s.Pos[seat] + Distance(s.Cfg, now - s.RunFrom[seat])) : s.Pos[seat];

        /// <summary>Cứ nhảy như đang nhảy thì lúc nào tới đích.</summary>
        public static long ArriveAt(LightState s, int seat) => s.Running(seat) ? s.RunFrom[seat] + (long)Math.Ceiling(TimeFor(s.Cfg, 1 - s.Pos[seat])) : long.MaxValue;

        public static void Stop(LightState s, int seat, long at) { s.Pos[seat] = PosAt(s, seat, at); s.RunFrom[seat] = -1; }

        public static void Catch(LightState s, int seat)
        {
            if (s.Pos[seat] > 0 || s.Running(seat)) s.Falls[seat]++;
            s.Pos[seat] = 0; s.RunFrom[seat] = -1;
        }

        /// <summary>Tới đích. Chỉ còn một người trên đường thì người đó bị loại.</summary>
        public static void Arrive(LightState s, int seat)
        {
            s.Pos[seat] = 1; s.RunFrom[seat] = -1;
            s.Arrived.Add(seat);
            if (s.Arrived.Count < s.Count - 1) return;
            s.Phase = LightPhase.Over;
            s.Out = Enumerable.Range(0, s.Count).First(i => !s.Arrived.Contains(i));
        }

        /// <summary>Hết giờ: loại người xa đích nhất, bằng nhau thì ai bị đưa về nhiều hơn, vẫn bằng thì bốc thăm.</summary>
        public static void TimeUp(LightState s, long now, Func<double> rng)
        {
            var left = Enumerable.Range(0, s.Count).Where(i => !s.Arrived.Contains(i)).ToList();
            foreach (int i in left) if (s.Running(i)) Stop(s, i, now);
            double far = left.Min(i => s.Pos[i]);
            left.RemoveAll(i => s.Pos[i] > far + 1e-9);
            int falls = left.Max(i => s.Falls[i]);
            left.RemoveAll(i => s.Falls[i] < falls);
            s.Phase = LightPhase.Over;
            s.Out = left[Math.Min(left.Count - 1, (int)(rng() * left.Count))];
        }

        public static int LengthOf(LightConfig c, LightColor light, Func<double> rng)
        {
            var (min, max) = light == LightColor.Green ? (c.GreenMinMs, c.GreenMaxMs) : light == LightColor.Yellow ? (c.YellowMinMs, c.YellowMaxMs) : (c.RedMinMs, c.RedMaxMs);
            return min + (int)(rng() * (max - min));
        }

        public static LightColor After(LightColor light) => light == LightColor.Green ? LightColor.Yellow : light == LightColor.Yellow ? LightColor.Red : LightColor.Green;
    }

    /// <summary>Bot thấy đèn vàng thì dừng, đôi khi tham nhảy cố thêm vài bước.</summary>
    public static class LightBots
    {
        // theo mức 0 Chậm, 1 Vừa, 2 Nhanh (cùng thứ tự Bots.Levels)
        static readonly (int go, int stop, double greed)[] Levels = { (480, 430, .34), (380, 360, .28), (300, 300, .22) };
        static (int go, int stop, double greed) Of(int level) => Levels[Math.Max(0, Math.Min(Levels.Length - 1, level))];

        /// <param name="hand">Bot này khéo hay vụng, 0..1, giữ nguyên cả màn.</param>
        public static int GoDelay(int level, double hand, Func<double> rng) => (int)(Of(level).go * (1.3 - .5 * hand) * (.6 + .9 * rng()));

        public static int StopDelay(int level, double hand, Func<double> rng)
        {
            var (_, stop, greed) = Of(level);
            double ms = stop * (1.25 - .45 * hand) * (.7 + .7 * rng());
            if (rng() < greed * (1.3 - .6 * hand)) ms += 150 + 450 * rng();
            return (int)ms;
        }
    }
}
