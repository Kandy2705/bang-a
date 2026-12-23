// Kiểm tra luật Bằng Á. Chạy trong Unity: Window > General > Test Runner > EditMode > Run All.
using System;
using System.Linq;
using Game.Features.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class RulesTests
    {
        static readonly Random R = new Random(1234);
        static double Rng() => R.NextDouble();

        static GameState Game(int n, int shooter, int[] scores = null, GameConfig cfg = null)
        {
            var players = Enumerable.Range(0, n).Select(i => new PlayerInfo("p" + i, "P" + i)).ToList();
            var s = Rules.CreateGame(players, cfg ?? new GameConfig(), Rng);
            s.Shooter = shooter;
            if (scores != null) s.Scores = (int[])scores.Clone();
            return s;
        }

        [Test]
        public void SixPlayers_TargetSlipAndLateNeighbor()
        {
            var s = Game(6, 0);
            Rules.Shoot(s, 3);
            CollectionAssert.AreEquivalent(new[] { 2, 4 }, Rules.MustPress(s));
            Assert.IsTrue(Rules.PressA(s, 2, 500).Value.Correct);
            Assert.IsNull(Rules.PressA(s, 2, 600));                 // chỉ lần bấm đầu
            Assert.IsFalse(Rules.PressA(s, 3, 700).Value.Correct);  // người bị bắn lỡ bấm
            Assert.IsNull(Rules.PressA(s, 4, 2100));                // quá cửa sổ
            var r = Rules.Resolve(s);
            Assert.AreEqual(2, r.Wrong.Count);
            Assert.AreEqual(2, r.ShooterGain);
            CollectionAssert.AreEqual(new[] { 2, 0, 1, -1, -1, 0 }, s.Scores); // điểm được âm, ghế 2 bấm đúng +1
            Rules.NextTurn(s);
            Assert.AreEqual(3, s.Shooter);
        }

        [Test]
        public void NobodyWrong_NeighborsGain()
        {
            var s = Game(5, 1, new[] { 3, 3, 3, 3, 3 });
            Rules.Shoot(s, 3); Rules.PressA(s, 2, 300); Rules.PressA(s, 4, 400);
            Assert.IsTrue(Rules.Resolve(s).Nobody);
            CollectionAssert.AreEqual(new[] { 3, 3, 4, 3, 4 }, s.Scores);
        }

        [Test]
        public void ShooterWrongPress_GetsNothing()
        {
            var s = Game(6, 0, new[] { 1, 1, 1, 1, 1, 1 });
            Rules.Shoot(s, 3); Rules.PressA(s, 2, 300); Rules.PressA(s, 4, 400); Rules.PressA(s, 5, 500); Rules.PressA(s, 0, 500);
            var r = Rules.Resolve(s);
            Assert.IsTrue(r.ShooterWrong); Assert.AreEqual(0, r.ShooterGain);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1, 2, 0 }, s.Scores);
        }

        [Test]
        public void NeighborShooter_Late_MinusOneNoGain()
        {
            var s = Game(4, 0, new[] { 5, 5, 5, 5 });
            Rules.Shoot(s, 1); Rules.PressA(s, 1, 200); Rules.PressA(s, 2, 300);
            Rules.Resolve(s);
            CollectionAssert.AreEqual(new[] { 4, 4, 6, 5 }, s.Scores);
        }

        [Test]
        public void NeighborShooter_Presses_GainsForTargetSlip()
        {
            var s = Game(4, 0, new[] { 5, 5, 5, 5 });
            Rules.Shoot(s, 1); Rules.PressA(s, 0, 300); Rules.PressA(s, 2, 300); Rules.PressA(s, 1, 350);
            Rules.Resolve(s);
            CollectionAssert.AreEqual(new[] { 6, 4, 6, 5 }, s.Scores);   // người bắn kêu Á đúng nhưng không được +1
        }

        [Test]
        public void WinAtFifteen()
        {
            var s = Game(4, 0, new[] { 14, 0, 0, 0 });
            Rules.Shoot(s, 2); Rules.PressA(s, 1, 300);
            var r = Rules.Resolve(s);
            Assert.AreEqual(0, r.Winner); Assert.AreEqual(Phase.Over, s.Phase); Assert.IsFalse(Rules.NextTurn(s));
        }

        [Test]
        public void ShootValidation_AndRandomTarget()
        {
            var s = Game(4, 0);
            Assert.IsFalse(Rules.Shoot(s, 0)); Assert.IsFalse(Rules.Shoot(s, 9));
            for (int k = 0; k < 200; k++) { int t = Rules.RandomTarget(s, Rng); Assert.That(t != 0 && t >= 0 && t < 4); }
            Assert.Throws<ArgumentException>(() => Game(3, 0));   // tối thiểu 4 người
        }

        static void PlayShot(GameState s, int target)
        {
            Assert.IsTrue(Rules.Shoot(s, target));
            foreach (int i in Rules.MustPress(s)) Rules.PressA(s, i, 100);
            Rules.Resolve(s); Rules.NextTurn(s);
        }

        [Test]
        public void PairLimit_BlocksThirdShot_AndResetsOnThirdPlayer()
        {
            var s = Game(4, 0);
            PlayShot(s, 1);
            Assert.AreEqual(-1, Rules.BlockedTarget(s));    // được bắn trả một phát
            PlayShot(s, 0);                                 // 0→1, 1→0: đủ 2 phát
            Assert.AreEqual(0, s.Shooter); Assert.AreEqual(1, Rules.BlockedTarget(s));
            Assert.IsFalse(Rules.Shoot(s, 1)); Assert.AreEqual(Phase.Aiming, s.Phase);
            for (int k = 0; k < 300; k++)
            {
                Assert.That(Rules.RandomTarget(s, Rng), Is.EqualTo(2).Or.EqualTo(3));
                Assert.That(Bots.PlanShot(s, Bots.Normal, Rng).Target, Is.EqualTo(2).Or.EqualTo(3));
            }
            PlayShot(s, 2);                                 // bắn người thứ ba: đếm lại
            Assert.AreEqual(1, s.PairShots); Assert.AreEqual(-1, Rules.BlockedTarget(s));
            PlayShot(s, 1);                                 // 0→2, 2→1: cặp mới
            Assert.AreEqual(1, s.PairShots);
            PlayShot(s, 0);                                 // 1 bắn 0 lại được
            Assert.AreEqual(0, s.Shooter);
        }

        [Test]
        public void PairLimit_CanBeChangedOrOff()
        {
            var one = Game(4, 0, null, new GameConfig { MaxPairShots = 1 });
            PlayShot(one, 1); Assert.AreEqual(0, Rules.BlockedTarget(one));
            var off = Game(4, 0, null, new GameConfig { MaxPairShots = 0 });
            for (int k = 0; k < 10; k++) PlayShot(off, off.Shooter == 0 ? 1 : 0);
            Assert.AreEqual(-1, Rules.BlockedTarget(off));
        }

        [Test]
        public void PairLimit_TwoPlayers_NeverRunsOutOfTargets()
        {
            var s = Game(2, 0, null, new GameConfig { MinPlayers = 2, WinScore = 99 });
            for (int k = 0; k < 10; k++) { Rules.Shoot(s, Rules.RandomTarget(s, Rng)); Rules.Resolve(s); Assert.IsTrue(Rules.NextTurn(s)); }
        }

        [Test]
        public void Window_ShrinksWithLeader()
        {
            int W(int lead) { var s = Game(4, 1, new[] { lead, 0, 0, 0 }, new GameConfig { WinScore = 5 }); Rules.Shoot(s, 2); return s.WindowMs; }
            Assert.AreEqual(1500, W(0)); Assert.AreEqual(1500, W(1));
            Assert.AreEqual(1000, W(2)); Assert.AreEqual(1000, W(3));
            Assert.AreEqual(500, W(4));
            var t = Game(4, 1, new[] { 12, 0, 0, 0 }, new GameConfig { WinScore = 15 }); Rules.Shoot(t, 2);
            Assert.AreEqual(500, t.WindowMs);
        }

        [Test]
        public void NegativeScores_AndWindowWhenLeaderNegative()
        {
            var s = Game(5, 0, new[] { 0, -2, 0, 0, 0 }, new GameConfig { WinScore = 5 });
            Rules.Shoot(s, 2); Rules.PressA(s, 1, 200); Rules.PressA(s, 2, 200);   // 1 đúng, 2 bị bắn lỡ kêu, 3 trễ
            Rules.Resolve(s);
            CollectionAssert.AreEqual(new[] { 2, -1, -1, -1, 0 }, s.Scores);
            var t = Game(4, 1, new[] { -1, -3, -2, -1 }, new GameConfig { WinScore = 5 }); Rules.Shoot(t, 2);
            Assert.AreEqual(1500, t.WindowMs);
        }

        [Test]
        public void PenaltyOff_WrongKeepPoints()
        {
            var s = Game(6, 0, new[] { 1, 1, 1, 1, 1, 1 }, new GameConfig { Penalty = false });
            Rules.Shoot(s, 3); Rules.PressA(s, 3, 300); Rules.PressA(s, 2, 300);
            Rules.Resolve(s);
            CollectionAssert.AreEqual(new[] { 3, 1, 2, 1, 1, 1 }, s.Scores);
        }

        [Test]
        public void BotsOnly_GameFinishes([Values(4, 5, 8)] int n)
        {
            var s = Game(n, 0, null, new GameConfig { WinScore = 5 });
            int turns = 0;
            while (s.Phase != Phase.Over && turns < 100000)
            {
                var plan = Bots.PlanShot(s, Bots.Normal, Rng);
                Rules.Shoot(s, plan.Target);
                for (int i = 0; i < n; i++) { int t = Bots.PlanReaction(s, i, Bots.Normal, Rng); if (t >= 0) Rules.PressA(s, i, t); }
                Rules.Resolve(s);
                if (s.Phase == Phase.Result) Rules.NextTurn(s);
                turns++;
            }
            Assert.AreEqual(Phase.Over, s.Phase);
        }
    }
}
