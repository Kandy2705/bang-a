// Bom chuyền tay: luật chơi thuần C#, dùng chung cho Unity và server (giống Rules.cs của Bằng Á).
// Chỉ ném được cho người ngồi cạnh, hai người không được ném qua ném lại mãi, cầm quá HoldMs thì bom tự bay đi. Ai cầm bom lúc nổ thì bị loại.
// Chơi theo màn thì mỗi màn nổ một quả (MaxOut = 1); chơi riêng thì tới khi còn một người.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public enum BombPhase { Ready, Holding, Flying, Boom, Over }

    /// <summary>Quả bom đổi mặt theo ba mức; mức cuối là mấy giây cuối (DangerMs).</summary>
    public static class BombStage { public const int Calm = 0, Worry = 1, Danger = 2; }

    [Serializable]
    public class BombConfig
    {
        public int FuseMinMs = 9000, FuseMaxMs = 20000;   // bom nổ ngẫu nhiên trong khoảng này
        public int DangerMs = 3000;       // còn bấy nhiêu thì bom sang mức cuối
        public int ReadyMs = 1700;        // bom bay từ giữa sân tới người cầm đầu tiên của vòng
        public int FirstReadyMs = 3200;   // vòng đầu lâu hơn, để mọi người tìm ra chỗ mình ngồi
        public int FlyMs = 480;           // bom bay từ người này sang người kia
        public int LateBoomMs = 300;      // hết giờ lúc bom đang bay: rơi tới nơi rồi mới nổ, sau chừng này
        public int HoldMs = 3000;         // cầm bom lâu tới chừng này thì bom tự bay ngẫu nhiên sang một người kế bên (0 = cầm bao lâu cũng được)
        public int EarlyThrowMs = 200;    // ném sớm hơn lúc bom tới tay chừng này vẫn nhận
        public int BoomMs = 3600;         // xem nổ và ai bị loại, rồi sang vòng sau
        public int MaxOut = 0;            // loại đủ bấy nhiêu người thì dừng; 0 = chơi tới khi còn một người
        public int MaxPairThrows = 2;     // hai người ném qua lại liền nhau được bấy nhiêu lần, lần sau phải ném cho người bên kia (0 = không giới hạn)
        public int MinPlayers = 2, MaxPlayers = 8;
    }

    public class BombState
    {
        public BombConfig Cfg;
        public List<PlayerInfo> Players;
        public bool[] Alive;
        public BombPhase Phase = BombPhase.Ready;
        public int Round;                 // vòng 1, 2, 3…; mỗi vòng một quả bom
        public int Holder = -1;           // người đang cầm, hoặc người sắp nhận khi bom đang bay
        public int From = -1;             // người vừa ném cho Holder
        public int PairThrows;            // số lần ném liền nhau trong cùng một cặp, tính cả lần gần nhất
        public int Stage;
        public List<int> OutOrder = new List<int>();   // ghế bị loại, ai trước đứng trước
        public int Winner = -1;
        public int Count => Players.Count;
        public int AliveCount => Alive.Count(a => a);
    }

    /// <summary>Lúc nào bom đổi mặt và nổ, tính từ khi người đầu tiên cầm bom.</summary>
    public struct BombFuse { public int WorryMs, DangerMs, BoomMs; }

    public static class BombRules
    {
        public static BombState Create(IList<PlayerInfo> players, BombConfig cfg = null)
        {
            cfg = cfg ?? new BombConfig();
            if (players.Count < cfg.MinPlayers || players.Count > cfg.MaxPlayers)
                throw new ArgumentException($"Cần từ {cfg.MinPlayers} tới {cfg.MaxPlayers} người chơi");
            return new BombState { Cfg = cfg, Players = new List<PlayerInfo>(players), Alive = players.Select(_ => true).ToArray() };
        }

        static int Pick(IList<int> from, Func<double> rng) => from[Math.Min(from.Count - 1, (int)(rng() * from.Count))];

        /// <summary>Vòng mới: bom rơi vào một người ngẫu nhiên trong số còn lại.</summary>
        public static bool StartRound(BombState s, Func<double> rng)
        {
            if (s.Phase == BombPhase.Over || (s.Round > 0 && s.Phase != BombPhase.Boom)) return false;
            s.Round++;
            s.Holder = Pick(Enumerable.Range(0, s.Count).Where(i => s.Alive[i]).ToList(), rng);
            s.From = -1; s.PairThrows = 0; s.Stage = BombStage.Calm;
            s.Phase = BombPhase.Ready;
            return true;
        }

        /// <summary>Hẹn giờ nổ. Còn ít người thì ngắn hơn. Ai cũng thấy đồng hồ đếm ngược, nên mặt bom đổi theo đúng giờ còn lại.</summary>
        public static BombFuse PlanFuse(BombState s, Func<double> rng)
        {
            double Between(double a, double b) => a + (b - a) * rng();
            double few = s.AliveCount >= 5 ? 1 : .6 + .08 * s.AliveCount;
            double boom = Between(s.Cfg.FuseMinMs, s.Cfg.FuseMaxMs) * few;
            return new BombFuse { WorryMs = (int)(boom * .45), DangerMs = (int)boom - s.Cfg.DangerMs, BoomMs = (int)boom };
        }

        /// <summary>Người còn chơi ngồi gần nhất ở mỗi bên. Chỉ còn hai người thì cả hai bên là một.</summary>
        public static List<int> Neighbors(BombState s, int seat)
        {
            var r = new List<int>();
            foreach (int dir in new[] { -1, 1 })
                for (int k = 1; k < s.Count; k++)
                {
                    int i = ((seat + dir * k) % s.Count + s.Count) % s.Count;
                    if (!s.Alive[i]) continue;
                    if (!r.Contains(i)) r.Add(i);
                    break;
                }
            return r;
        }

        /// <summary>
        /// Người ngồi cạnh mà người đang cầm bom không được ném trả lúc này (-1 = ném bên nào cũng được),
        /// vì hai người đã ném qua lại đủ MaxPairThrows lần. Chỉ còn hai người thì không cấm, kẻo hết người để ném.
        /// </summary>
        public static int BlockedTarget(BombState s) =>
            s.From >= 0 && s.Cfg.MaxPairThrows > 0 && s.PairThrows >= s.Cfg.MaxPairThrows && Neighbors(s, s.Holder).Count > 1 ? s.From : -1;

        /// <summary>Những người mà người đang cầm bom được ném cho.</summary>
        public static List<int> Targets(BombState s)
        {
            var r = Neighbors(s, s.Holder);
            r.Remove(BlockedTarget(s));
            return r;
        }

        /// <summary>Bom tự bay đi thì tới ai: ngẫu nhiên trong những người được phép ném cho.</summary>
        public static int RandomTarget(BombState s, Func<double> rng) => Pick(Targets(s), rng);

        public static bool CanThrow(BombState s, int from, int to) =>
            s.Phase == BombPhase.Holding && from == s.Holder && Targets(s).Contains(to);

        public static bool Throw(BombState s, int from, int to)
        {
            if (!CanThrow(s, from, to)) return false;
            s.PairThrows = to == s.From ? s.PairThrows + 1 : 1;
            s.From = from; s.Holder = to;
            s.Phase = BombPhase.Flying;
            return true;
        }

        public static bool Land(BombState s)
        {
            if (s.Phase != BombPhase.Flying && s.Phase != BombPhase.Ready) return false;
            s.Phase = BombPhase.Holding;
            return true;
        }

        /// <summary>Bom nổ: người đang cầm bị loại. Trả về ghế đó, -1 nếu bom chưa nằm trên tay ai.</summary>
        public static int Explode(BombState s)
        {
            if (s.Phase != BombPhase.Holding) return -1;
            int seat = s.Holder;
            s.Alive[seat] = false;
            s.OutOrder.Add(seat);
            bool enough = s.Cfg.MaxOut > 0 && s.OutOrder.Count >= s.Cfg.MaxOut;
            if (s.AliveCount <= 1) s.Winner = Array.IndexOf(s.Alive, true);
            s.Phase = enough || s.AliveCount <= 1 ? BombPhase.Over : BombPhase.Boom;
            return seat;
        }
    }

    /// <summary>Cách bot chơi: cầm bom bao lâu rồi ném cho ai.</summary>
    public static class BombBots
    {
        // theo mức 0 Chậm, 1 Vừa, 2 Nhanh (cùng thứ tự Bots.Levels)
        static readonly (int min, int max)[] Hold = { (1100, 3200), (700, 2300), (420, 1400) };

        public static int PlanDelay(int level, int stage, Func<double> rng)
        {
            var (min, max) = Hold[Math.Max(0, Math.Min(Hold.Length - 1, level))];
            double t = min + (max - min) * (rng() + rng()) / 2;
            if (rng() < .1) t *= 1.7;   // thỉnh thoảng cầm lì cho hồi hộp
            return (int)(t * (stage == BombStage.Danger ? .5 : stage == BombStage.Worry ? .75 : 1));
        }

        public static int PlanTarget(BombState s, Func<double> rng)
        {
            var others = BombRules.Targets(s);
            if (others.Count > 1 && rng() < .5) others.Remove(s.From);   // ném trả thì dễ bị trả lại, nên hay ném tiếp sang bên kia
            return others[Math.Min(others.Count - 1, (int)(rng() * others.Count))];
        }
    }
}
