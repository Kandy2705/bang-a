// Bằng Á: cách bot chơi. Chỉ trả về kế hoạch (bắn ai, bấm Á lúc nào), không tự hẹn giờ.
using System;
using System.Collections.Generic;

namespace Game.Features.Gameplay.Core
{
    public class BotLevel
    {
        public string Key, Label, Hint;
        public int ReactMin, ReactMax;   // thời gian phản ứng (ms từ BANG). Vượt 2 giây là không kịp.
        public double Forget;            // quên bấm hẳn
        public double TargetSlip;        // bị bắn mà lỡ miệng kêu Á
        public double OtherSlip;         // ngồi ngoài mà bấm nhầm
        public int AimMin, AimMax;       // nghĩ bao lâu trước khi bắn
        public double Stall;             // câu giờ tới hết 5 giây
    }

    public struct ShotPlan
    {
        public int Target;
        public int DelayMs;   // -1 = để hết giờ tự bắn
    }

    public static class Bots
    {
        public static readonly BotLevel Slow = new BotLevel { Key = "cham", Label = "Chậm", Hint = "Hay quên, hay lỡ miệng", ReactMin = 650, ReactMax = 2300, Forget = 0.08, TargetSlip = 0.14, OtherSlip = 0.04, AimMin = 1200, AimMax = 3800, Stall = 0.08 };
        public static readonly BotLevel Normal = new BotLevel { Key = "vua", Label = "Vừa", Hint = "Như người thường", ReactMin = 420, ReactMax = 1700, Forget = 0.05, TargetSlip = 0.08, OtherSlip = 0.025, AimMin = 800, AimMax = 3000, Stall = 0.05 };
        public static readonly BotLevel Fast = new BotLevel { Key = "nhanh", Label = "Nhanh", Hint = "Nhanh, ít khi sai", ReactMin = 260, ReactMax = 950, Forget = 0.02, TargetSlip = 0.04, OtherSlip = 0.01, AimMin = 500, AimMax = 2200, Stall = 0.03 };
        public static readonly IList<BotLevel> Levels = new[] { Slow, Normal, Fast };

        static double Lerp(double a, double b, double k) => a + (b - a) * k;
        // Phân bố tam giác: hay rơi vào giữa khoảng, thỉnh thoảng ra hai đầu.
        static double Tri(int lo, int hi, Func<double> rng) => Lerp(lo, hi, (rng() + rng()) / 2);

        /// <summary>Bot đang cầm súng: chờ bao lâu rồi bắn ai.</summary>
        public static ShotPlan PlanShot(GameState s, BotLevel L, Func<double> rng)
        {
            int target;
            var last = s.LastResult;
            // 30% bắn trả người vừa bắn mình cho có "thù" (trừ khi hai người đã bắn qua lại hết số lần cho phép).
            if (last != null && last.Shooter != s.Shooter && last.Shooter != Rules.BlockedTarget(s) && rng() < 0.3) target = last.Shooter;
            else target = Rules.RandomTarget(s, rng);
            int delay = rng() < L.Stall ? -1 : (int)Math.Round(Tri(L.AimMin, L.AimMax, rng));
            return new ShotPlan { Target = target, DelayMs = delay };
        }

        static double K(GameState s) => Math.Min(1, Math.Max(.25, s.WindowMs / 2000.0));

        /// <summary>Bot ở ghế i sẽ bấm Á lúc nào (ms từ BANG), -1 là không bấm.</summary>
        public static int PlanReaction(GameState s, int i, BotLevel L, Func<double> rng)
        {
            switch (Rules.RoleOf(s, i))
            {
                // Thông số bot đặt cho cửa sổ 2 giây; cửa sổ ngắn hơn thì bot nhanh tay hơn theo tỉ lệ
                // (không nhanh hơn 180 ms), để vẫn có lúc kịp lúc trễ như người thật.
                case Role.Neighbor:
                    if (rng() < L.Forget) return -1;
                    return Math.Max(180, (int)Math.Round(Tri(L.ReactMin, L.ReactMax, rng) * K(s)));
                case Role.Target:
                    return rng() < L.TargetSlip ? Math.Max(120, (int)Math.Round(Lerp(180, 900, rng()) * K(s))) : -1;
                default:
                    return rng() < L.OtherSlip ? Math.Max(150, (int)Math.Round(Lerp(250, 1300, rng()) * K(s))) : -1;
            }
        }
    }
}
