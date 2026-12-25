// Kiểm tra luật Kéo co. Chạy trong Unity: Window > General > Test Runner > EditMode > Run All.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class TugRulesTests
    {
        static List<PlayerInfo> People(int n) => Enumerable.Range(0, n).Select(i => new PlayerInfo("p" + i, "P" + i)).ToList();
        static TugReferee Referee(int n, int seed, Func<int, bool> bot, int level = 2) => new TugReferee(People(n), new TugConfig(), bot, level, new Random(seed).NextDouble);

        [Test]
        public void OnlyEvenPeople_SplitIntoEqualRandomTeams()
        {
            var rnd = new Random(1);
            for (int n = 0; n < 11; n++)
            {
                bool ok = n == 2 || n == 4 || n == 6 || n == 8;
                Assert.AreEqual(ok, TugRules.Fits(new TugConfig(), n));
                if (!ok) { Assert.Throws<ArgumentException>(() => TugRules.Create(People(n), rnd.NextDouble)); continue; }
                Assert.AreEqual(n / 2, TugRules.Create(People(n), rnd.NextDouble).Members(0).Count());
            }
            var with0 = new int[8];
            for (int k = 0; k < 4000; k++)
            {
                var s = TugRules.Create(People(8), rnd.NextDouble);
                for (int i = 1; i < 8; i++) if (s.Team[i] == s.Team[0]) with0[i]++;
            }
            for (int i = 1; i < 8; i++) Assert.That(with0[i] / 4000f, Is.InRange(.39f, .47f), "ai cũng phải có cơ hội cùng đội như nhau");
        }

        [Test]
        public void BeatsSpeedUp_AndEveryPressBelongsToTheNearestBeat()
        {
            var c = new TugConfig();
            Assert.Less(c.GoodMs * 2, c.LastGapMs);
            for (int b = 0; b < c.MaxBeats; b++)
            {
                int at = TugRules.BeatAt(c, b);
                foreach (int off in new[] { -c.GoodMs, 0, c.GoodMs }) Assert.AreEqual(b, TugRules.NearestBeat(c, at + off));
                if (b > 0) Assert.LessOrEqual(TugRules.GapMs(c, b), TugRules.GapMs(c, b - 1));
            }
            Assert.AreEqual(-1, TugRules.NearestBeat(c, 500));
            Assert.AreEqual(-1, TugRules.NearestBeat(c, TugRules.BeatAt(c, c.MaxBeats - 1) + 2000));
        }

        [Test]
        public void MashingTheButton_DoesNotPull()
        {
            var g = Referee(2, 3, _ => false);
            var c = g.State.Cfg;
            int hits = 0;
            g.Judged += (seat, b, grade) => { if (grade != TugGrade.Miss) hits++; };
            g.Start(0);
            for (int t = 0; g.State.Phase == TugPhase.Playing; t += 40)
            {
                g.Tick(t);
                int b = TugRules.NearestBeat(c, t);
                if (b >= 0) g.Hit(0, b, t - TugRules.BeatAt(c, b), t);
            }
            Assert.LessOrEqual(hits, 1);
        }

        [Test]
        public void BetterTeamWins_AndOnlyItsRivalsWorstPlayerIsOut()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var g = Referee(4, seed, _ => false);
                var s = g.State; var c = s.Cfg;
                var bad = s.Members(1).ToList();
                int won = -1, outSeat = -1, ends = 0;
                g.Finished += (w, o) => { won = w; outSeat = o; ends++; };
                g.Start(1000);
                for (int b = 0; b < c.MaxBeats && s.Phase == TugPhase.Playing; b++)
                {
                    long at = 1000 + TugRules.BeatAt(c, b);
                    foreach (int i in s.Members(0)) g.Hit(i, b, 10, at + 10);
                    g.Hit(bad[0], b, 100, at + 100);               // trúng tạm
                    if (b % 2 == 0) g.Hit(bad[1], b, 100, at + 100);   // bỏ một nửa số nhịp
                }
                g.Tick(100000);
                Assert.AreEqual((0, bad[1], 1), (won, outSeat, ends));
                Assert.AreEqual(-1, s.Rope, 1e-6);
            }
        }

        [Test]
        public void SlowNetworkStillCounts_ButNotTheFutureOrAClosedBeat()
        {
            var g = Referee(2, 5, _ => false);
            var c = g.State.Cfg;
            g.Start(0);
            int at = TugRules.BeatAt(c, 0);
            Assert.IsFalse(g.Hit(0, 0, 0, at - 400), "báo trúng một nhịp chưa tới");
            Assert.IsFalse(g.Hit(0, 5, 0, at), "báo trúng một nhịp còn xa");
            Assert.IsFalse(g.Hit(0, 0, int.MinValue, at));
            Assert.IsTrue(g.Hit(0, 0, 5, at + 350), "tin tới trễ vì mạng");
            Assert.AreEqual(TugGrade.Perfect, g.State.Grades[0][0]);
            Assert.IsFalse(g.Hit(0, 0, 5, at + 351), "một nhịp bấm hai lần");
            Assert.IsFalse(g.Hit(1, 0, 5, at + c.GoodMs + c.LateMs + 1), "nhịp đã chốt");
            Assert.IsFalse(g.Hit(7, 1, 0, TugRules.BeatAt(c, 1)));
        }

        [Test]
        public void NobodyPresses_StillEndsWithOneOut()
        {
            var g = Referee(6, 6, _ => false);
            g.Start(0); g.Tick(200000);
            Assert.AreEqual(TugPhase.Over, g.State.Phase);
            Assert.AreEqual(1 - g.State.WinTeam, g.State.Team[g.State.Out]);
        }

        [Test]
        public void BotsPlayWholeRounds()
        {
            int left = 0, runs = 0, crossed = 0; var times = new List<long>();
            foreach (int n in new[] { 2, 4, 6, 8 })
                for (int level = 0; level < 3; level++)
                    for (int seed = 0; seed < 60; seed++)
                    {
                        var g = Referee(n, seed * 31 + n, _ => true, level);
                        int closed = 0, ends = 0;
                        g.BeatClosed += (b, rope) => { Assert.AreEqual(closed++, b); Assert.That(rope, Is.InRange(-1.0, 1.0)); };
                        g.Finished += (w, o) => { ends++; Assert.AreEqual(1 - w, g.State.Team[o]); };
                        g.Start(0);
                        long t = 0;
                        for (; g.State.Phase == TugPhase.Playing && t < 60000; t += 16) g.Tick(t);
                        Assert.AreEqual(1, ends);
                        times.Add(t); runs++; if (Math.Abs(g.State.Rope) > .999) crossed++; if (g.State.WinTeam == 0) left++;
                    }
            Assert.That(left / (float)runs, Is.InRange(.42f, .58f), "một bên thắng nhiều hơn hẳn");
            UnityEngine.Debug.Log($"Kéo co: bot chơi trung bình {times.Average() / 1000:0.0}s, ngắn nhất {times.Min() / 1000f:0.0}s, dài nhất {times.Max() / 1000f:0.0}s, dây qua vạch {100f * crossed / runs:0}%");
            Assert.That(crossed / (float)runs, Is.InRange(.3f, .85f), "dây nên qua vạch thường xuyên, nhưng không phải lúc nào cũng qua");
            Assert.Less(times.Max(), 40000);
        }

        [Test]
        public void EvenPeople_DrawTugMoreOften_OddNever()
        {
            var tug = new PartyGame(9, "Kéo co", 2, 8, evenOnly: true, share: .6);
            var all = PartyGames.All.Append(tug).ToArray();
            var rnd = new Random(8);
            for (int people = 2; people <= 8; people++)
            {
                var fit = all.Where(g => g.Fits(people)).ToList();
                Assert.AreEqual(people % 2 == 0, fit.Contains(tug));
                var count = all.ToDictionary(g => g.Id, _ => 0);
                for (int k = 0; k < 6000; k++) count[PartyRules.Pick(fit, rnd.NextDouble).Id]++;
                if (people % 2 == 0) Assert.That(count[9] / 6000f, Is.InRange(.57f, .63f));
                var others = fit.Where(g => g != tug).Select(g => count[g.Id]).ToList();
                Assert.Less(others.Max() - others.Min(), 400, "các trò còn lại chia đều");
            }
            Assert.AreSame(tug, PartyRules.Pick(new List<PartyGame> { tug }, () => .99));
        }
    }
}
