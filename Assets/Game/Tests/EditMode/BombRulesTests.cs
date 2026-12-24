// Kiểm tra luật Bom chuyền tay. Chạy trong Unity: Window > General > Test Runner > EditMode > Run All.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class BombRulesTests
    {
        static List<PlayerInfo> People(int n) => Enumerable.Range(0, n).Select(i => new PlayerInfo("p" + i, "P" + i)).ToList();

        static BombReferee Referee(int n, int seed, Func<int, bool> bot, BombConfig cfg = null, int level = 1)
        {
            var r = new Random(seed);
            return new BombReferee(People(n), cfg ?? new BombConfig(), bot, level, r.NextDouble);
        }

        static BombState Holding(int n, int holder)
        {
            var s = BombRules.Create(People(n));
            BombRules.StartRound(s, () => 0);
            s.Holder = holder;
            BombRules.Land(s);
            return s;
        }

        [Test]
        public void OnlyHolderThrows_AndOnlyToSomeoneStillIn()
        {
            var s = Holding(5, 2);
            s.Alive[1] = false;
            Assert.IsFalse(BombRules.Throw(s, 4, 3), "không cầm bom mà ném được");
            Assert.IsFalse(BombRules.Throw(s, 2, 2), "ném cho chính mình");
            Assert.IsFalse(BombRules.Throw(s, 2, 1), "ném cho người đã bị loại");
            Assert.IsFalse(BombRules.Throw(s, 2, 4), "ném cho người ngồi xa");
            Assert.IsFalse(BombRules.Throw(s, 2, 9), "ném ra ngoài bàn");
            Assert.IsTrue(BombRules.Throw(s, 2, 3));
            Assert.IsFalse(BombRules.Throw(s, 3, 4), "bom chưa rơi tới tay");
            BombRules.Land(s);
            Assert.IsTrue(BombRules.Throw(s, 3, 2), "được ném trả");
        }

        [Test]
        public void NeighborsSkipPeopleWhoAreOut()
        {
            var s = Holding(6, 0);
            CollectionAssert.AreEqual(new[] { 5, 1 }, BombRules.Neighbors(s, 0));
            s.Alive[5] = s.Alive[1] = s.Alive[2] = false;
            CollectionAssert.AreEqual(new[] { 4, 3 }, BombRules.Neighbors(s, 0));
            s.Alive[4] = false;
            CollectionAssert.AreEqual(new[] { 3 }, BombRules.Neighbors(s, 0));
        }

        static void Pass(BombState s, int to) { Assert.IsTrue(BombRules.Throw(s, s.Holder, to), $"không ném được {s.Holder} → {to}"); BombRules.Land(s); }

        [Test]
        public void BackAndForthIsBlockedAfterTwoThrows()
        {
            var s = Holding(5, 0);
            Pass(s, 1);
            Assert.AreEqual(-1, BombRules.BlockedTarget(s), "được ném trả một lần");
            Pass(s, 0);
            Assert.AreEqual(1, BombRules.BlockedTarget(s));
            CollectionAssert.AreEqual(new[] { 4 }, BombRules.Targets(s));
            Assert.IsFalse(BombRules.Throw(s, 0, 1), "ném qua ném lại mãi");
            for (int k = 0; k < 200; k++) Assert.AreEqual(4, BombBots.PlanTarget(s, new Random(k).NextDouble));
            Pass(s, 4);                                  // sang người khác: đếm lại
            Assert.AreEqual(-1, BombRules.BlockedTarget(s));
            Pass(s, 0);
            CollectionAssert.AreEqual(new[] { 1 }, BombRules.Targets(s));
        }

        [Test]
        public void TwoPeopleLeft_BackAndForthIsAllowed()
        {
            var s = Holding(2, 0);
            for (int k = 0; k < 10; k++) Pass(s, 1 - s.Holder);
            Assert.AreEqual(-1, BombRules.BlockedTarget(s));
        }

        [Test]
        public void HolderIsOut_LastOneWins()
        {
            var s = Holding(3, 1);
            Assert.AreEqual(1, BombRules.Explode(s));
            Assert.AreEqual(BombPhase.Boom, s.Phase);
            Assert.IsTrue(BombRules.StartRound(s, () => 0));
            Assert.AreNotEqual(1, s.Holder, "bom không rơi vào người đã bị loại");
            s.Holder = 0; BombRules.Land(s);
            BombRules.Explode(s);
            Assert.AreEqual(BombPhase.Over, s.Phase);
            Assert.AreEqual(2, s.Winner);
            CollectionAssert.AreEqual(new[] { 1, 0 }, s.OutOrder);
            Assert.IsFalse(BombRules.StartRound(s, () => 0));
        }

        [Test]
        public void FuseIsRandomAndStagesComeInOrder()
        {
            var rnd = new Random(7);
            var s = BombRules.Create(People(8));
            var booms = new HashSet<int>();
            for (int i = 0; i < 500; i++)
            {
                var f = BombRules.PlanFuse(s, rnd.NextDouble);
                Assert.Greater(f.WorryMs, 2000);
                Assert.Greater(f.DangerMs, f.WorryMs + 500);
                Assert.Greater(f.BoomMs, f.DangerMs + 500);
                Assert.That(f.BoomMs, Is.InRange(s.Cfg.FuseMinMs, s.Cfg.FuseMaxMs));
                booms.Add(f.BoomMs);
            }
            Assert.Greater(booms.Count, 400);
        }

        [Test]
        public void BotsPlayWholeGames()
        {
            int blocked = 0, missed = 0, all = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                int n = 2 + seed % 7;
                var g = Referee(n, seed, _ => true, null, seed % 3);
                var outs = new List<int>(); int rounds = 0, throws = 0;
                g.RoundStarted += (r, h, ms) => { rounds++; Assert.IsTrue(g.State.Alive[h]); };
                g.Thrown += (a, b, ms) => { throws++; Assert.IsTrue(g.State.Alive[a] && g.State.Alive[b] && a != b); CollectionAssert.Contains(BombRules.Neighbors(g.State, a), b, "bot ném cho người ngồi xa"); };
                g.Thrown += (a, b, ms) => { all++; if (g.Bounced) blocked++; };
                g.Stunned += (seat, ms) => { missed++; Assert.IsTrue(g.State.Alive[seat]); };
                g.Exploded += seat => outs.Add(seat);
                g.Start(0);
                long now = 0;
                while (g.State.Phase != BombPhase.Over && now < 1000000) g.Tick(now += 15);
                Assert.AreEqual(BombPhase.Over, g.State.Phase, $"ván {seed} không kết thúc");
                Assert.AreEqual(n - 1, outs.Distinct().Count());
                Assert.AreEqual(n - 1, rounds);
                Assert.Greater(throws, rounds);
                Assert.IsTrue(g.State.Alive[g.State.Winner]);
            }
            Assert.That(blocked / (float)all, Is.InRange(.04f, .25f), "bot đỡ khiên quá ít hoặc quá nhiều");
            Assert.Greater(missed, 50, "bot không bao giờ mở khiên hụt");
        }

        [Test]
        public void HumanWhoNeverThrowsIsOut()
        {
            var g = Referee(4, 3, _ => false, new BombConfig { HoldMs = 0 });
            g.Start(0);
            int first = g.State.Holder, seat = -1;
            g.Exploded += s => seat = s;
            for (long t = 0; seat < 0 && t < 60000; t += 15) g.Tick(t);
            Assert.AreEqual(first, seat);
        }

        [Test]
        public void HoldingTooLong_BombFliesToARandomNeighbor()
        {
            int left = 0, right = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                // không ai ném cả: bom vẫn phải tự đi, đúng luật chỉ sang người kế bên và không qua lại mãi
                var g = Referee(5, seed, _ => false, new BombConfig { MaxOut = 1 });
                long now = 0, landed = g.State.Cfg.FirstReadyMs, blew = -1;
                int throws = 0;
                g.Thrown += (a, b, ms) =>
                {
                    Assert.AreEqual(landed + g.State.Cfg.HoldMs, now, "không phải đúng 3 giây");
                    if (b == (a + 1) % 5) right++; else { Assert.AreEqual((a + 4) % 5, b); left++; }
                    landed = now + ms; throws++;
                    Assert.LessOrEqual(g.State.PairThrows, g.State.Cfg.MaxPairThrows);
                };
                g.Exploded += s => blew = now;
                g.Start(0);
                while (blew < 0 && now < 60000) g.Tick(++now);
                Assert.Greater(blew, 0);
                Assert.Greater(throws, 0);
            }
            Assert.Greater(left, 150); Assert.Greater(right, 150);
        }

        [Test]
        public void TimeRunsOutInTheAir_ReceiverIsOut()
        {
            // người thật ném qua ném lại không ngừng: lúc hết giờ bom gần như luôn đang bay
            for (int seed = 0; seed < 50; seed++)
            {
                var g = Referee(3, seed, _ => false);
                int seat = -1, to = -1;
                g.Thrown += (a, b, ms) => to = b;
                g.Exploded += s => seat = s;
                g.Start(0);
                for (long t = 0; seat < 0 && t < 60000; t += 15) { g.Tick(t); if (seat < 0) g.Throw(g.State.Holder, (g.State.Holder + 1) % 3, t); }
                Assert.AreEqual(to, seat);
            }
        }

        [Test]
        public void CountdownMatchesTheExplosion()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var g = Referee(4, seed, _ => true, new BombConfig { MaxOut = 1 }, 2);
                long now = 0, boom = -1, blew = -1;
                int late = 0;   // hết giờ rồi mà bom còn dội khiên thì nổ trễ thêm mỗi lần một cú bay
                g.Thrown += (a, b, ms) => { if (boom >= 0 && now >= boom - 1) late++; };
                void Check() { if (boom < 0) boom = now + g.FuseLeftMs; Assert.AreEqual(boom, now + g.FuseLeftMs, 1.5, "đồng hồ nhảy giờ"); }
                g.RoundStarted += (r, h, ms) => { Check(); Assert.GreaterOrEqual(g.FuseLeftMs - ms, 6000); };
                g.Thrown += (a, b, ms) => { if (late == 0) Check(); };
                g.StageChanged += stage => { Check(); if (stage == BombStage.Danger) Assert.AreEqual(g.State.Cfg.DangerMs, g.FuseLeftMs, 1.5); };
                g.Exploded += s => blew = now;
                g.Start(0);
                while (blew < 0 && now < 60000) g.Tick(++now);
                Assert.That(blew, Is.InRange(boom - 1, boom + (g.State.Cfg.FlyMs + g.State.Cfg.LateBoomMs) * (1 + late) + 1));
            }
        }

        [Test]
        public void SomeoneLeaves_BotThrowsForThem()
        {
            var left = new HashSet<int>();
            var g = Referee(4, 5, i => left.Contains(i));
            g.Start(0);
            g.Tick(g.State.Cfg.FirstReadyMs);
            int holder = g.State.Holder, thrower = -1;
            g.Thrown += (a, b, ms) => thrower = a;
            left.Add(holder); g.TakeOver(holder, 4000);
            for (long t = 4000; thrower < 0 && t < 11000; t += 15) g.Tick(t);
            Assert.AreEqual(holder, thrower);
        }

        [Test]
        public void ThrowingJustBeforeTheBombLands_StillCounts()
        {
            var g = Referee(3, 2, _ => false);
            g.Start(0);
            int h = g.State.Holder, a = (h + 1) % 3, land = g.State.Cfg.FirstReadyMs, early = g.State.Cfg.EarlyThrowMs;
            Assert.IsFalse(g.Throw(h, a, land - early - 1), "bom còn xa tay mà đã ném được");
            Assert.IsTrue(g.Throw(h, a, land - 50));
            Assert.IsFalse(g.Throw(h, a, land - 40), "bom không còn ở tay mà vẫn ném được");
            land = land - 50 + g.State.Cfg.FlyMs;
            Assert.IsTrue(g.Throw(a, h, land - 50));
            Assert.AreEqual(h, g.State.Holder);
        }

        /* ---------- khiên ---------- */
        /// <summary>Không có bot, bom đã nằm trên tay một người và vừa được ném sang người kế bên lúc <paramref name="at"/>.</summary>
        static BombReferee Thrown(int n, int seed, out int from, out int to, out long at, BombConfig cfg = null)
        {
            var g = Referee(n, seed, _ => false, cfg ?? new BombConfig { HoldMs = 0 });
            g.Start(0);
            at = g.State.Cfg.FirstReadyMs + 100;
            g.Tick(at);
            from = g.State.Holder; to = BombRules.Targets(g.State)[0];
            Assert.IsTrue(g.Throw(from, to, at));
            return g;
        }

        [Test]
        public void ShieldInTime_BombGoesBackToTheThrower()
        {
            var g = Thrown(5, 1, out int from, out int to, out long at);
            long land = at + g.State.Cfg.FlyMs, now = 0, back = -1;
            int stunned = 0;
            g.Thrown += (a, b, ms) => { Assert.AreEqual((to, from), (a, b)); Assert.IsTrue(g.Bounced); back = now; };
            g.Stunned += (s, ms) => stunned++;
            Assert.IsTrue(g.Shield(to, true, land - 250));
            Assert.IsFalse(g.Shield(to, true, land - 200), "khiên đang mở mà mở thêm");
            for (now = land - 200; now < land + g.State.Cfg.FlyMs + 2000; now++) g.Tick(now);
            Assert.AreEqual(land, back, "bom dội ngay lúc chạm khiên");
            Assert.AreEqual(from, g.State.Holder);
            Assert.AreEqual(0, stunned, "đỡ được mà vẫn choáng");
            Assert.AreEqual(to, BombRules.BlockedTarget(g.State), "bị dội rồi thì phải ném sang bên kia");
        }

        [Test]
        public void ShieldTooEarly_StunsForOneSecond()
        {
            var g = Thrown(5, 2, out int from, out int to, out long at);
            var c = g.State.Cfg;
            long stunAt = -1, now = at;
            g.Stunned += (s, ms) => { Assert.AreEqual((to, 1000), (s, ms)); stunAt = now; };
            Assert.IsTrue(g.Shield(to, true, at));
            for (; now <= at + c.FlyMs + 50; now++) g.Tick(now);
            Assert.AreEqual(at + c.ShieldMs, stunAt);
            Assert.AreEqual(to, g.State.Holder, "mở sớm thì bom vẫn trúng");
            int next = BombRules.Targets(g.State).First(i => i != from);
            Assert.IsFalse(g.Throw(to, next, stunAt + 900), "đang choáng mà ném được");
            Assert.IsFalse(g.Shield(to, false, stunAt + 950), "đang choáng mà mở khiên được");
            Assert.IsTrue(g.Throw(to, next, stunAt + 1001));
        }

        [Test]
        public void ShieldWithNoBombComing_AlsoStuns_AndHolderCannotShield()
        {
            var g = Thrown(5, 3, out int from, out int to, out long at);
            int hit = -1, far = Enumerable.Range(0, 5).First(i => i != from && i != to);
            g.Stunned += (s, ms) => hit = s;
            Assert.IsTrue(g.Shield(far, false, at + 10));
            g.Tick(at + 10 + g.State.Cfg.ShieldMs);
            Assert.AreEqual(far, hit);
            g.Tick(at + 3000);
            Assert.IsFalse(g.State.Stun[far]);
            hit = -1;
            Assert.IsFalse(g.Shield(to, false, at + 3000), "đang cầm bom mà mở khiên");
            g.Tick(at + 5000);
            Assert.AreEqual(-1, hit);
        }

        [Test]
        public void ShieldPressedInTime_ButTheMessageIsLate_StillCounts()
        {
            foreach (var (late, incoming, ok) in new[] { (300, true, true), (300, false, false), (500, true, false) })
            {
                var g = Thrown(4, 4, out int from, out int to, out long at);
                Assert.AreEqual(ok, g.Shield(to, incoming, at + g.State.Cfg.FlyMs + late), $"trễ {late}, đang bay tới: {incoming}");
                Assert.AreEqual(ok ? from : to, g.State.Holder);
            }
        }

        [Test]
        public void OutOfTimeInTheAir_ShieldSendsTheBoomBack()
        {
            var g = Thrown(4, 5, out int a, out int b, out long now);
            int seat = -1;
            g.Exploded += s => seat = s;
            g.Tick(now += g.State.Cfg.FlyMs);
            while (seat < 0 && now < 60000)
            {
                int from = g.State.Holder, to = BombRules.Targets(g.State)[0];
                Assert.IsTrue(g.Throw(from, to, now));
                bool last = g.FuseLeftMs < g.State.Cfg.FlyMs;
                long land = now + g.State.Cfg.FlyMs;
                if (last) Assert.IsTrue(g.Shield(to, true, land - 100));
                now = land; g.Tick(now);
                if (!last) continue;
                Assert.AreEqual(from, g.State.Holder);
                g.Tick(now += 2000);
                Assert.AreEqual(from, seat, "bom hết giờ dội về thì người ném bị loại");
            }
            Assert.GreaterOrEqual(seat, 0);
        }

        [Test]
        public void FirstBombOfTheRound_BouncesToANeighbor()
        {
            var g = Referee(5, 6, _ => false);
            g.Start(0);
            int me = g.State.Holder, to = -1;
            g.Thrown += (a, b, ms) => to = b;
            Assert.IsTrue(g.Shield(me, true, g.State.Cfg.FirstReadyMs - 200));
            g.Tick(g.State.Cfg.FirstReadyMs);
            CollectionAssert.Contains(BombRules.Neighbors(g.State, me), to);
        }

        [Test]
        public void MaxOut_StopsEarly()
        {
            var g = Referee(6, 1, _ => true, new BombConfig { MaxOut = 1 });
            g.Start(0);
            for (long t = 0; t < 60000; t += 15) g.Tick(t);
            Assert.AreEqual(BombPhase.Over, g.State.Phase);
            Assert.AreEqual(5, g.State.AliveCount);
            Assert.AreEqual(-1, g.State.Winner);
        }
    }
}
