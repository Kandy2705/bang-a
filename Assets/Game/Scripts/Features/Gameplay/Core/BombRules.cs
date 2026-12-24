// Bom chuyền tay: luật chơi thuần C#, dùng chung cho Unity và server (giống Rules.cs của Bằng Á).
// Ai cầm bom lúc nổ thì bị loại; người bị loại vẫn ngồi xem. Người trụ lại cuối cùng thắng.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public enum BombPhase { Ready, Holding, Flying, Boom, Over }

    /// <summary>Quả bom đổi mặt theo ba mức. Mức chỉ nói "sắp nổ", không nói còn mấy giây.</summary>
    public static class BombStage { public const int Calm = 0, Worry = 1, Danger = 2; }

    [Serializable]
    public class BombConfig
    {
        public int FuseMinMs = 9000, FuseMaxMs = 20000;   // bom nổ ngẫu nhiên trong khoảng này
        public int ReadyMs = 1700;        // bom bay từ giữa sân tới người cầm đầu tiên của vòng
        public int FirstReadyMs = 3200;   // vòng đầu lâu hơn, để mọi người tìm ra chỗ mình ngồi
        public int FlyMs = 480;           // bom bay từ người này sang người kia
        public int LateBoomMs = 300;      // hết giờ lúc bom đang bay: rơi tới nơi rồi mới nổ, sau chừng này
        public int EarlyThrowMs = 200;    // ném sớm hơn lúc bom tới tay chừng này vẫn nhận
        public int BoomMs = 3600;         // xem nổ và ai bị loại, rồi sang vòng sau
        public int MaxOut = 0;            // loại đủ bấy nhiêu người thì dừng; 0 = chơi tới khi còn một người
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
            s.From = -1; s.Stage = BombStage.Calm;
            s.Phase = BombPhase.Ready;
            return true;
        }

        /// <summary>Hẹn giờ nổ. Còn ít người thì ngắn hơn. Các mốc đổi mặt cũng ngẫu nhiên, nên nhìn mặt bom không tính ra được lúc nổ.</summary>
        public static BombFuse PlanFuse(BombState s, Func<double> rng)
        {
            double Between(double a, double b) => a + (b - a) * rng();
            double few = s.AliveCount >= 5 ? 1 : .6 + .08 * s.AliveCount;
            double boom = Between(s.Cfg.FuseMinMs, s.Cfg.FuseMaxMs) * few;
            double worry = boom * Between(.35, .6);
            double danger = worry + (boom - worry) * Between(.35, .7);
            return new BombFuse { WorryMs = (int)worry, DangerMs = (int)danger, BoomMs = (int)boom };
        }

        public static bool CanThrow(BombState s, int from, int to) =>
            s.Phase == BombPhase.Holding && from == s.Holder && to != from && to >= 0 && to < s.Count && s.Alive[to];

        public static bool Throw(BombState s, int from, int to)
        {
            if (!CanThrow(s, from, to)) return false;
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

        /// <summary>Thứ hạng: người còn trụ đứng đầu, rồi tới người bị loại sau cùng.</summary>
        public static List<int> Ranking(BombState s) =>
            Enumerable.Range(0, s.Count).Where(i => s.Alive[i]).Concat(Enumerable.Reverse(s.OutOrder)).ToList();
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
            var others = Enumerable.Range(0, s.Count).Where(i => s.Alive[i] && i != s.Holder).ToList();
            if (others.Count > 1 && rng() < .75) others.Remove(s.From);   // ít khi ném trả ngay
            return others[Math.Min(others.Count - 1, (int)(rng() * others.Count))];
        }
    }
}
