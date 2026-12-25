// Thò thụt: luật chơi thuần C#, dùng chung cho Unity và server.
// Quản trò ở giữa thò hoặc thụt, ai cũng phải bấm theo động tác đó, đừng nghe miệng hô. Sai hoặc không kịp bấm thì mất một mạng, hết mạng trước thì bị loại.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public enum PeekPhase { Playing, Over }
    public enum PeekAct { None, Out, In }     // Out là thò, In là thụt

    [Serializable]
    public class PeekConfig
    {
        public int Lives = 3;
        public int ReadyMs = 2500;                                          // từ lúc bắt đầu tới lượt đầu tiên
        public int FirstWindowMs = 1300, LastWindowMs = 700, WindowStepMs = 24;   // có bao lâu để bấm, mỗi lượt ngắn đi một chút
        public int HonestCues = 4;                                          // mấy lượt đầu quản trò làm thật, cho mọi người quen
        public int FullTrickCues = 12;                                      // tới lượt này thì lừa hết cỡ
        public int GapMs = 700, RushGapMs = 220, DragGapMs = 1900;          // nghỉ giữa hai lượt: thường, dồn dập, câu giờ
        public int ShowMs = 450;                                            // ai cũng bấm rồi thì vẫn để yên động tác chừng này
        public int SlackMs = 250;                                           // chờ tin bấm tới trễ vì mạng
        public int MaxCues = 60;                                            // chơi mãi không ai hết mạng thì chốt màn
        public int MinPlayers = 2, MaxPlayers = 8;
    }

    /// <summary>Một lượt của quản trò.</summary>
    public class PeekCue
    {
        public int Index;
        public PeekAct Act;               // động tác thật, phải làm theo cái này
        public PeekAct Feint;             // nhứ trước động tác này rồi mới làm thật, None là không nhứ
        public int FeintMs;               // động tác thật ra sau chừng này: thời gian nhứ, hoặc tiếng hô đi trước
        public PeekAct Say;               // miệng hô gì, None là im
        public int SayMs;                 // hô lúc nào so với động tác thật, âm là hô trước
        public int WindowMs;              // có bao lâu để bấm, tính từ động tác thật
        public int GapMs;                 // nghỉ bao lâu rồi mới tới lượt này
        public bool Lie => Say != PeekAct.None && Say != Act;
        public int EndMs => FeintMs + WindowMs;
    }

    public class PeekState
    {
        public PeekConfig Cfg;
        public List<PlayerInfo> Players;
        public PeekPhase Phase = PeekPhase.Playing;
        public int[] Lives;
        public int[] Slow;                // tổng thời gian phản ứng, để phân định khi hai người hết mạng cùng lúc
        public PeekCue Cue;               // lượt đang mở, null là đang nghỉ
        public PeekAct[] Answer;
        public int Cues;                  // đã xong mấy lượt
        public int Out = -1;
        public int Count => Players.Count;
    }

    public static class PeekRules
    {
        public static PeekState Create(IList<PlayerInfo> players, PeekConfig cfg = null)
        {
            cfg = cfg ?? new PeekConfig();
            int n = players.Count;
            if (n < cfg.MinPlayers || n > cfg.MaxPlayers) throw new ArgumentException($"Thò thụt cần từ {cfg.MinPlayers} tới {cfg.MaxPlayers} người");
            return new PeekState { Cfg = cfg, Players = new List<PlayerInfo>(players), Lives = Enumerable.Repeat(cfg.Lives, n).ToArray(), Slow = new int[n], Answer = new PeekAct[n] };
        }

        public static PeekAct Other(PeekAct a) => a == PeekAct.Out ? PeekAct.In : a == PeekAct.In ? PeekAct.Out : PeekAct.None;
        public static int WindowMs(PeekConfig c, int cue) => Math.Max(c.LastWindowMs, c.FirstWindowMs - c.WindowStepMs * cue);

        public static void Open(PeekState s, PeekCue cue) { s.Cue = cue; Array.Clear(s.Answer, 0, s.Count); }

        /// <summary>Mỗi lượt chỉ tính lần bấm đầu tiên. Bấm theo cú nhứ thì cũng là đã bấm.</summary>
        /// <param name="ms">Bấm lúc nào, tính từ lúc lượt này hiện ra (kể cả đoạn nhứ).</param>
        public static bool Press(PeekState s, int seat, PeekAct act, int ms)
        {
            if (s.Phase != PeekPhase.Playing || s.Cue == null || seat < 0 || seat >= s.Count || act == PeekAct.None || s.Answer[seat] != PeekAct.None || ms > s.Cue.EndMs) return false;
            s.Answer[seat] = act;
            s.Slow[seat] += Math.Max(0, ms - s.Cue.FeintMs);
            return true;
        }

        /// <summary>Chốt lượt. Trả về những ai vừa mất mạng.</summary>
        public static bool[] Close(PeekState s, Func<double> rng)
        {
            var wrong = new bool[s.Count];
            for (int i = 0; i < s.Count; i++)
            {
                if (s.Answer[i] == s.Cue.Act) continue;
                wrong[i] = true;
                s.Lives[i]--;
                if (s.Answer[i] == PeekAct.None) s.Slow[i] += s.Cue.WindowMs;
            }
            s.Cue = null; s.Cues++;
            int low = s.Lives.Min();
            if (low <= 0 || s.Cues >= s.Cfg.MaxCues)
            {
                var worst = Enumerable.Range(0, s.Count).Where(i => s.Lives[i] == low).ToList();
                int slow = worst.Max(i => s.Slow[i]);
                worst.RemoveAll(i => s.Slow[i] < slow);
                s.Phase = PeekPhase.Over;
                s.Out = worst[Math.Min(worst.Count - 1, (int)(rng() * worst.Count))];
            }
            return wrong;
        }
    }

    /// <summary>
    /// Quản trò láu cá. Chiêu tăng dần theo lượt: hô ngược, im lặng, hô sớm hoặc hô trễ, nhứ giả, dồn dập rồi câu giờ,
    /// và lặp một động tác nhiều lần cho quen tay rồi đổi. Động tác thật luôn đúng, nên nhìn kỹ là làm đúng được.
    /// </summary>
    public class PeekTrickster
    {
        readonly PeekConfig _cfg;
        readonly Func<double> _rng;
        PeekAct _last;
        int _streak;              // còn lặp động tác cũ mấy lần nữa; hết thì đổi
        bool _trap;               // đang gài bẫy lặp
        int _tempo;               // còn mấy lượt theo nhịp đang chọn
        bool _rush;

        public PeekTrickster(PeekConfig cfg, Func<double> rng) { _cfg = cfg; _rng = rng; }

        bool Chance(double p) => _rng() < p;
        int Between(int a, int b) => a + (int)(_rng() * (b - a));

        public PeekCue Next(int index)
        {
            // 0 là còn hiền, 1 là lừa hết cỡ
            double sly = index < _cfg.HonestCues ? 0 : Math.Min(1, (index - _cfg.HonestCues + 1.0) / (_cfg.FullTrickCues - _cfg.HonestCues));
            var cue = new PeekCue { Index = index, Act = NextAct(sly), WindowMs = PeekRules.WindowMs(_cfg, index), GapMs = NextGap(sly) };
            cue.Say = cue.Act;
            if (sly <= 0) return cue;

            if (Chance(.3 + .35 * sly)) cue.Say = PeekRules.Other(cue.Act);
            else if (Chance(.15)) cue.Say = PeekAct.None;
            if (cue.Say != PeekAct.None && Chance(.5 * sly)) cue.SayMs = Chance(.6) ? -Between(80, 260) : Between(80, 300);
            if (Chance(.35 * sly))
            {
                cue.Feint = Chance(.8) ? PeekRules.Other(cue.Act) : cue.Act;
                cue.FeintMs = Between(260, 480);
            }
            // hô sớm mà không nhứ: lượt mở ra bằng tiếng hô, một lát sau mới thấy động tác
            if (cue.Feint == PeekAct.None && cue.SayMs < 0) cue.FeintMs = -cue.SayMs;
            return cue;
        }

        PeekAct NextAct(double sly)
        {
            if (_streak > 0) { _streak--; return _last; }
            if (_trap) { _trap = false; return _last = PeekRules.Other(_last); }
            _last = Chance(.5) ? PeekAct.Out : PeekAct.In;
            if (Chance(.3 * sly)) { _trap = true; _streak = Between(2, 5); }
            return _last;
        }

        int NextGap(double sly)
        {
            if (sly <= 0) return _cfg.GapMs;
            if (_tempo <= 0) { _rush = Chance(.35 + .2 * sly); _tempo = _rush ? Between(3, 6) : Between(2, 4); }
            _tempo--;
            if (_rush) return _cfg.RushGapMs + Between(0, 120);
            return Chance(.3) ? Between(_cfg.GapMs * 2, _cfg.DragGapMs) : Between(_cfg.GapMs / 2, _cfg.GapMs * 3 / 2);
        }
    }

    /// <summary>Bot nhìn quản trò mà bấm, dễ dính nhất khi vừa bị hô ngược vừa bị nhứ.</summary>
    public static class PeekBots
    {
        // theo mức 0 Chậm, 1 Vừa, 2 Nhanh (cùng thứ tự Bots.Levels)
        static readonly (int react, double slip)[] Levels = { (560, .06), (490, .045), (430, .03) };

        /// <param name="hand">Bot này khéo hay vụng, 0..1, giữ nguyên cả màn.</param>
        /// <returns>Bấm gì, lúc nào (tính từ lúc lượt hiện ra). Trễ hơn hạn thì coi như không kịp.</returns>
        public static (PeekAct act, int ms) Plan(int level, double hand, PeekCue cue, Func<double> rng)
        {
            var (react, slip) = Levels[Math.Max(0, Math.Min(Levels.Length - 1, level))];
            double clumsy = 1.35 - .7 * hand;
            int ms = cue.FeintMs + (int)(react * (1.15 - .3 * hand) * (.7 + .7 * rng()));
            if (cue.Feint == PeekRules.Other(cue.Act) && rng() < .11 * clumsy) return (cue.Feint, cue.FeintMs / 2 + (int)(rng() * 150));
            bool wrong = rng() < (slip + (cue.Lie ? .07 : 0)) * clumsy;
            return (wrong ? PeekRules.Other(cue.Act) : cue.Act, ms);
        }
    }
}
