// Kiểm tra luật Thò thụt. Chạy trong Unity: Window > General > Test Runner > EditMode > Run All.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class PeekRulesTests
    {
        static List<PlayerInfo> People(int n) => Enumerable.Range(0, n).Select(i => new PlayerInfo("p" + i, "P" + i)).ToList();
        static PeekReferee Referee(int n, int seed, Func<int, bool> bot, PeekConfig cfg = null) => new PeekReferee(People(n), cfg ?? new PeekConfig(), bot, 2, new Random(seed).NextDouble);

        [Test]
        public void FollowTheMoveNotTheVoice_WrongOrLateCostsALife()
        {
            var s = PeekRules.Create(People(4));
            PeekRules.Open(s, new PeekCue { Act = PeekAct.Out, Say = PeekAct.In, WindowMs = 1000 });
            Assert.IsTrue(PeekRules.Press(s, 0, PeekAct.Out, 400));
            Assert.IsTrue(PeekRules.Press(s, 1, PeekAct.In, 400));
            Assert.IsFalse(PeekRules.Press(s, 1, PeekAct.Out, 500), "chỉ tính lần bấm đầu");
            Assert.IsFalse(PeekRules.Press(s, 2, PeekAct.Out, 1001), "quá hạn");
            CollectionAssert.AreEqual(new[] { false, true, true, true }, PeekRules.Close(s, () => 0));
            CollectionAssert.AreEqual(new[] { 3, 2, 2, 2 }, s.Lives);
        }

        [Test]
        public void ThirdMistakeIsOut_SlowerOneWhenTwoFallTogether()
        {
            var s = PeekRules.Create(People(3));
            for (int k = 0; k < 3; k++)
            {
                Assert.AreEqual(PeekPhase.Playing, s.Phase);
                PeekRules.Open(s, new PeekCue { Index = k, Act = PeekAct.In, WindowMs = 1000 });
                PeekRules.Press(s, 0, PeekAct.In, 900);
                PeekRules.Press(s, 1, PeekAct.Out, 300);
                PeekRules.Press(s, 2, PeekAct.Out, 310);
                PeekRules.Close(s, () => 0);
            }
            Assert.AreEqual(PeekPhase.Over, s.Phase);
            Assert.AreEqual(2, s.Out);
        }

        [Test]
        public void BossIsHonestAtFirst_ThenLiesFeintsAndChangesPace()
        {
            var c = new PeekConfig();
            int lies = 0, feints = 0, quiet = 0, rush = 0, drag = 0, total = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                var boss = new PeekTrickster(c, new Random(seed).NextDouble);
                int same = 0;
                var last = PeekAct.None;
                for (int k = 0; k < 40; k++)
                {
                    var q = boss.Next(k);
                    Assert.AreNotEqual(PeekAct.None, q.Act);
                    Assert.GreaterOrEqual(q.WindowMs, c.LastWindowMs, "lúc nào cũng phải đủ giờ để nhìn rồi bấm");
                    same = q.Act == last ? same + 1 : 0;
                    last = q.Act;
                    Assert.Less(same, 20);
                    if (k < c.HonestCues) { Assert.IsTrue(q.Say == q.Act && q.Feint == PeekAct.None && q.GapMs == c.GapMs); continue; }
                    total++;
                    if (q.Lie) lies++;
                    if (q.Feint != PeekAct.None) feints++;
                    if (q.Say == PeekAct.None) quiet++;
                    if (q.GapMs < c.GapMs / 2) rush++;
                    if (q.GapMs >= c.GapMs * 2) drag++;
                }
            }
            Assert.That(lies / (float)total, Is.InRange(.4f, .75f));
            foreach (int x in new[] { feints, quiet, rush, drag }) Assert.Greater(x, total / 40);
        }

        [Test]
        public void PerfectPlayerBeatsBots_IdlePlayerIsOutFirst()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var g = Referee(5, seed, i => i > 1);
                PeekCue cue = null;
                long at = 0, t = 0;
                int ends = 0;
                g.Cued += q => { cue = q; at = t; };
                g.Finished += _ => ends++;
                g.Start(0);
                while (g.State.Phase == PeekPhase.Playing)
                {
                    g.Tick(t += 15);
                    if (cue != null && t - at > cue.FeintMs + 350) { g.Press(0, cue.Index, cue.Act, (int)(t - at), t); cue = null; }
                }
                Assert.AreEqual(1, ends);
                Assert.AreEqual(3, g.State.Lives[0]);
                Assert.AreEqual(1, g.State.Out);
            }
        }

        [Test]
        public void LatePacketStillCounts_OldCueDoesNot()
        {
            var g = Referee(2, 4, _ => false);
            PeekCue cue = null;
            g.Cued += q => cue = q;
            g.Start(0);
            long t = g.State.Cfg.ReadyMs;
            g.Tick(t);
            Assert.IsFalse(g.Press(0, cue.Index + 1, cue.Act, 100, t + 100));
            Assert.IsTrue(g.Press(0, cue.Index, cue.Act, cue.EndMs - 20, t + cue.EndMs + 150), "bấm kịp, mạng trễ");
            g.Tick(t + cue.EndMs + g.State.Cfg.SlackMs);   // vừa chốt lượt này, chưa tới lượt sau
            Assert.AreEqual(1, g.State.Cues);
            Assert.AreEqual(3, g.State.Lives[0]);
        }
    }
}
