// Kiểm tra luật Đèn xanh đèn đỏ. Chạy trong Unity: Window > General > Test Runner > EditMode > Run All.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class LightRulesTests
    {
        static List<PlayerInfo> People(int n) => Enumerable.Range(0, n).Select(i => new PlayerInfo("p" + i, "P" + i)).ToList();
        static LightReferee Referee(int n, int seed, Func<int, bool> bot, LightConfig cfg = null) => new LightReferee(People(n), cfg ?? new LightConfig(), bot, 2, new Random(seed).NextDouble);

        /// <summary>Chạy tới khi đèn đổi sang màu này, trả về lúc đổi.</summary>
        static long Until(LightReferee g, LightColor light, ref long t)
        {
            while (g.State.Light != light) g.Tick(++t);
            return g.State.LightAt;
        }

        [Test]
        public void DistanceAndTimeMatch_AndTappingIsSlowerThanHolding()
        {
            var c = new LightConfig();
            Assert.AreEqual(1, LightRules.Distance(c, c.RunMs), 1e-9);
            foreach (double d in new[] { .001, .1, .5, 1 }) Assert.AreEqual(d, LightRules.Distance(c, LightRules.TimeFor(c, d)), 1e-9);
            Assert.Less(10 * LightRules.Distance(c, 200), LightRules.Distance(c, 2000) * .5);
        }

        [Test]
        public void RunningOnRed_GoesBackToStart_StoppingInTimeDoesNot()
        {
            var g = Referee(3, 1, _ => false);
            var caught = new List<int>();
            g.Caught += caught.Add;
            long t = 0;
            g.Start(0);
            Assert.IsFalse(g.Move(0, true, 100, 100), "chưa tới đèn xanh đầu tiên thì chưa nhảy được");
            Until(g, LightColor.Green, ref t);
            for (int i = 0; i < 3; i++) Assert.IsTrue(g.Move(i, true, t, t));
            long red = Until(g, LightColor.Red, ref t);
            // người 0 thả kịp nhưng tin tới trễ, người 1 thả sau khi hết châm chước, người 2 không thả
            long late = red + g.State.Cfg.GraceMs + 200;
            Assert.IsTrue(g.Move(0, false, red + 100, late));
            g.Move(1, false, late, late);
            g.Tick(red + 1000);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, caught);
            Assert.Greater(g.State.Pos[0], 0);
            Assert.AreEqual(0, g.State.Pos[1] + g.State.Pos[2]);
            // đang đứng yên mà nhúc nhích lúc đèn đỏ cũng bị
            g.Move(0, true, red + 1100, red + 1100);
            Assert.AreEqual(0, g.State.Pos[0]);
        }

        [Test]
        public void LastOneOnTheTrackIsOut_AndTheFarthestWhenTimeIsUp()
        {
            var g = Referee(2, 2, i => i == 0);
            int outSeat = -1;
            g.Finished += s => outSeat = s;
            g.Start(0);
            for (long t = 0; outSeat < 0; t += 15) g.Tick(t);
            Assert.AreEqual(1, outSeat, "người đứng yên phải thua bot");
            Assert.AreEqual(0, g.State.Arrived.Single());

            g = Referee(3, 3, _ => false);
            g.Finished += s => outSeat = s;
            g.Start(0);
            long now = 0;
            Until(g, LightColor.Green, ref now);
            for (int i = 0; i < 3; i++) g.Move(i, true, now, now);
            for (int i = 0; i < 3; i++) g.Move(i, false, now + 300 + i * 200, now + 300 + i * 200);
            g.Tick(g.State.Cfg.LimitMs);
            Assert.AreEqual(0, outSeat);
        }

        [Test]
        public void BotsFinishInReasonableTime()
        {
            foreach (int n in new[] { 2, 5, 8 })
                for (int seed = 0; seed < 60; seed++)
                {
                    var g = Referee(n, seed, _ => true);
                    int ends = 0;
                    g.Finished += _ => ends++;
                    g.Start(0);
                    long t = 0;
                    while (g.State.Phase == LightPhase.Playing) g.Tick(t += 15);
                    g.Tick(t + 5000);
                    Assert.AreEqual(1, ends);
                    Assert.IsFalse(g.State.Arrived.Contains(g.State.Out));
                    Assert.That(t, Is.InRange(15000, g.State.Cfg.LimitMs + 100));
                }
        }
    }
}
