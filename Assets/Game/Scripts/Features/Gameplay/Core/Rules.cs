// Bằng Á: luật chơi thuần C#, không dùng UnityEngine (asmdef BangA.Core bật noEngineReferences).
// Server online sau này có thể dùng lại nguyên file này. Cùng luật với web/js/rules.js.
// Thời gian luôn do bên gọi đưa vào: PressA nhận số ms tính từ lúc BANG.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public enum Phase { Aiming, Window, Result, Over }
    public enum Role { Target, Neighbor, Other }
    public enum WrongReason { TargetPressed, Late, WrongPress }

    [Serializable]
    public class GameConfig
    {
        public int WinScore = 5;       // có người chạm số điểm này thì hết màn, người thấp điểm nhất bị loại
        public int AimMs = 5000;       // 5 giây để chọn, hết giờ tự bắn
        public int WindowMs = 1500;    // cửa sổ bấm Á lúc đầu ván (sau đó giảm dần, xem WindowMsFor)
        public bool SpeedUp = false;   // rút ngắn cửa sổ theo điểm người dẫn đầu (GDD mục 6)
        public bool Penalty = true;    // người sai bị -1 (luật GDD). Tắt thì chỉ người bắn được cộng.
        public bool CorrectBonus = true; // người ngồi cạnh bấm Á kịp được +1
        public int MaxPairShots = 2;   // hai người chỉ được bắn qua bắn lại liên tiếp tối đa bấy nhiêu phát (0 = không giới hạn)
        public int MinPlayers = 4;
        public int MaxPlayers = 8;
    }

    public class PlayerInfo
    {
        public string Id;
        public string Name;
        public PlayerInfo(string id, string name) { Id = id; Name = name; }
    }

    public struct PressResult
    {
        public int Player;
        public Role Role;
        public bool Correct;
        public int TMs;
    }

    public struct WrongEntry
    {
        public int Player;
        public WrongReason Reason;
    }

    public class TurnResult
    {
        public int Turn, Shooter, Target;
        public List<WrongEntry> Wrong = new List<WrongEntry>();
        public List<int> Correct = new List<int>();
        public bool ShooterWrong;
        public int ShooterGain;
        public int[] Before, After;
        public bool Nobody => Wrong.Count == 0;
        public bool Tie;               // đã có người đủ điểm nhưng chưa rõ ai thấp nhất: chơi tiếp
        public int Loser = -1;         // ghế bị loại, -1 nếu chưa hết màn
    }

    public class GameState
    {
        public GameConfig Cfg;
        public List<PlayerInfo> Players;
        public int[] Scores;
        public Phase Phase = Phase.Aiming;
        public int Turn = 1;
        public int Shooter;
        public int Target = -1;
        public int LastShooter = -1;   // người bắn phát gần nhất
        public int PairShots;          // số phát liên tiếp trong cùng một cặp, tính cả phát gần nhất
        public int WindowMs;
        public Dictionary<int, int> Presses = new Dictionary<int, int>(); // ghế → ms từ BANG (chỉ lần đầu)
        public TurnResult LastResult;
        public int Loser = -1;         // người thấp điểm nhất lúc hết màn
        public int Count => Players.Count;
    }

    public static class Rules
    {
        /// <summary>Tạo ván mới. Người bắn đầu tiên chọn ngẫu nhiên. rng trả về số trong [0,1).</summary>
        public static GameState CreateGame(IList<PlayerInfo> players, GameConfig cfg, Func<double> rng)
        {
            cfg = cfg ?? new GameConfig();
            int n = players.Count;
            if (n < cfg.MinPlayers || n > cfg.MaxPlayers)
                throw new ArgumentException($"Cần từ {cfg.MinPlayers} tới {cfg.MaxPlayers} người chơi");
            return new GameState
            {
                Cfg = cfg,
                Players = new List<PlayerInfo>(players),
                Scores = new int[n],
                Shooter = (int)(rng() * n),
                WindowMs = cfg.WindowMs,
            };
        }

        /// <summary>
        /// Thời gian bấm Á giảm dần theo điểm của người đang dẫn đầu so với điểm thắng:
        /// 40% đầu đường 1,5 giây, 40% tiếp 1 giây, 20% cuối 0,5 giây.
        /// Ví dụ chơi tới 5: dẫn đầu 0–1 điểm 1,5s, 2–3 điểm 1s, 4 điểm 0,5s.
        /// </summary>
        public static int WindowMsFor(GameState s)
        {
            int lead = s.Scores.Length == 0 ? 0 : s.Scores.Max();
            int win = Math.Max(1, s.Cfg.WinScore);
            if (lead * 5 < win * 2) return 1500;   // lead < 40%
            if (lead * 5 < win * 4) return 1000;   // lead < 80%
            return 500;
        }

        /// <summary>Hai ghế ngồi cạnh ghế i trên vòng tròn.</summary>
        public static int[] Neighbors(int n, int i) => new[] { (i - 1 + n) % n, (i + 1) % n };

        public static int[] MustPress(GameState s) => Neighbors(s.Count, s.Target);

        /// <summary>Vai trò của ghế i trong cửa sổ Á hiện tại. Người bắn ngồi cạnh người bị bắn cũng phải bấm.</summary>
        public static Role RoleOf(GameState s, int i)
        {
            if (s.Target < 0) return Role.Other;
            if (i == s.Target) return Role.Target;
            return Array.IndexOf(Neighbors(s.Count, s.Target), i) >= 0 ? Role.Neighbor : Role.Other;
        }

        /// <summary>
        /// Người đang cầm súng không được bắn ai lúc này (-1 = bắn ai cũng được).
        /// Người cầm súng luôn là người vừa bị bắn, nên chỉ có thể bị cấm bắn trả người vừa bắn mình,
        /// khi hai người đã bắn qua lại đủ MaxPairShots phát liền. Bắn người khác một phát là đếm lại từ đầu.
        /// </summary>
        public static int BlockedTarget(GameState s)
        {
            if (s.Phase != Phase.Aiming || s.Count <= 2) return -1;   // chỉ có 2 người thì không cấm, kẻo hết người để bắn
            return s.Cfg.MaxPairShots > 0 && s.PairShots >= s.Cfg.MaxPairShots ? s.LastShooter : -1;
        }

        /// <summary>Người bắn chọn target, mở cửa sổ Á.</summary>
        public static bool Shoot(GameState s, int target)
        {
            if (s.Phase != Phase.Aiming) return false;
            if (target < 0 || target >= s.Count || target == s.Shooter) return false;
            if (target == BlockedTarget(s)) return false;
            s.PairShots = target == s.LastShooter ? s.PairShots + 1 : 1;
            s.LastShooter = s.Shooter;
            s.Target = target;
            s.Presses.Clear();
            s.WindowMs = WindowMsFor(s);
            s.Phase = Phase.Window;
            return true;
        }

        /// <summary>Mục tiêu ngẫu nhiên khi hết 5 giây, bỏ qua người đang bị cấm bắn.</summary>
        public static int RandomTarget(GameState s, Func<double> rng)
        {
            int blocked = BlockedTarget(s);
            var free = Enumerable.Range(0, s.Count).Where(i => i != s.Shooter && i != blocked).ToList();
            return free[(int)(rng() * free.Count)];
        }

        /// <summary>Ghế i bấm Á lúc tMs (từ BANG). Chỉ lần bấm đầu trong cửa sổ được tính. Trả về null nếu không tính.</summary>
        public static PressResult? PressA(GameState s, int i, int tMs)
        {
            if (s.Phase != Phase.Window) return null;
            if (s.Presses.ContainsKey(i)) return null;
            if (tMs < 0 || tMs > s.WindowMs) return null;
            s.Presses[i] = tMs;
            var role = RoleOf(s, i);
            return new PressResult { Player = i, Role = role, Correct = role == Role.Neighbor, TMs = tMs };
        }

        /// <summary>
        /// Đóng cửa sổ Á và tính điểm. Có người đủ điểm và chỉ một người thấp nhất thì hết màn; hoà thấp nhất thì chơi tiếp.
        /// Sai: người bị bắn lỡ bấm, người ngồi cạnh không bấm kịp, người ngoài bấm nhầm.
        /// Người ngồi cạnh bấm Á kịp được +1 (trừ người bắn).
        /// Mỗi người sai -1 (điểm có thể âm). Người bắn +1 cho mỗi người sai, trừ khi chính
        /// người bắn cũng sai (ví dụ ván 3 người không bấm kịp): khi đó không được +1 nào.
        /// </summary>
        public static TurnResult Resolve(GameState s)
        {
            if (s.Phase != Phase.Window) return null;
            int n = s.Count;
            var r = new TurnResult { Turn = s.Turn, Shooter = s.Shooter, Target = s.Target, Before = (int[])s.Scores.Clone() };
            for (int i = 0; i < n; i++)
            {
                var role = RoleOf(s, i);
                bool pressed = s.Presses.ContainsKey(i);
                if (role == Role.Target && pressed) r.Wrong.Add(new WrongEntry { Player = i, Reason = WrongReason.TargetPressed });
                else if (role == Role.Neighbor && !pressed) r.Wrong.Add(new WrongEntry { Player = i, Reason = WrongReason.Late });
                else if (role == Role.Other && pressed) r.Wrong.Add(new WrongEntry { Player = i, Reason = WrongReason.WrongPress });
                else if (role == Role.Neighbor && pressed) r.Correct.Add(i);
            }
            r.ShooterWrong = r.Wrong.Any(w => w.Player == s.Shooter);
            r.ShooterGain = r.ShooterWrong ? 0 : r.Wrong.Count;

            var delta = new int[n];
            if (s.Cfg.Penalty) foreach (var w in r.Wrong) delta[w.Player] -= 1;
            delta[s.Shooter] += r.ShooterGain;
            // người bắn ngồi cạnh vẫn phải kêu Á (chậm thì -1) nhưng không được +1: tự chọn lúc bắn nên bấm kịp là chắc
            if (s.Cfg.CorrectBonus) foreach (var c in r.Correct) if (c != s.Shooter) delta[c] += 1;
            for (int i = 0; i < n; i++) s.Scores[i] += delta[i];   // điểm được xuống âm
            r.After = (int[])s.Scores.Clone();

            if (s.Scores.Max() >= s.Cfg.WinScore)
            {
                var low = Lowest(s.Scores);
                if (low.Count == 1) r.Loser = low[0];
                else r.Tie = true;
            }

            s.LastResult = r;
            s.Loser = r.Loser;
            s.Phase = r.Loser >= 0 ? Phase.Over : Phase.Result;
            return r;
        }

        /// <summary>Lượt sau: người vừa bị bắn cầm súng.</summary>
        public static bool NextTurn(GameState s)
        {
            if (s.Phase != Phase.Result) return false;
            s.Shooter = s.Target;
            s.Target = -1;
            s.Presses.Clear();
            s.Turn++;
            s.Phase = Phase.Aiming;
            return true;
        }

        /// <summary>Những ghế đang thấp điểm nhất.</summary>
        public static List<int> Lowest(int[] scores)
        {
            int min = scores.Min();
            return Enumerable.Range(0, scores.Length).Where(i => scores[i] == min).ToList();
        }
    }
}
