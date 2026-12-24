// Kiểm tra cách chơi theo màn. Chạy trong Unity: Window > General > Test Runner > EditMode > Run All.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class PartyTests
    {
        const int A = 1 << PartyGames.BangA, B = 1 << PartyGames.BombPass;

        [Test]
        public void MaxRounds_DependsOnPeopleAndGames()
        {
            Assert.AreEqual(7, PartyRules.MaxRounds(A | B, 8));
            Assert.AreEqual(7, PartyRules.MaxRounds(B, 8));
            Assert.AreEqual(5, PartyRules.MaxRounds(A, 8), "Bằng Á cần ít nhất 4 người, nên dừng khi còn 3");
            Assert.AreEqual(1, PartyRules.MaxRounds(A, 4));
            Assert.AreEqual(1, PartyRules.MaxRounds(A | B, 2));
            Assert.AreEqual(0, PartyRules.MaxRounds(A, 3));
            Assert.AreEqual(0, PartyRules.MaxRounds(0, 8));
        }

        [Test]
        public void Fix_MakesAnyChoicePlayable()
        {
            for (int people = 2; people <= 8; people++)
                for (int g = 0; g < 4; g++)
                    for (int r = -1; r < 10; r++)
                    {
                        int games = g, rounds = r;
                        PartyRules.Fix(people, ref games, ref rounds);
                        Assert.IsNotEmpty(PartyRules.Playable(games, people));
                        Assert.That(rounds, Is.InRange(1, PartyRules.MaxRounds(games, people)));
                        Assert.AreEqual(g, games & g, "không được bỏ trò người ta đã chọn");
                    }
        }

        [Test]
        public void EightPeopleFiveRounds_ThreeSurvivors()
        {
            var rnd = new Random(5);
            var s = PartyRules.Create(8, A | B, 5, rnd.NextDouble);
            var seen = new HashSet<int>();
            for (int seat = 0; seat < 5; seat++)
            {
                int announced = s.NextGame;
                Assert.IsTrue(PartyRules.NextRound(s));
                Assert.AreEqual(announced, s.Game); Assert.AreEqual(seat + 1, s.Round);
                Assert.IsTrue(PartyRules.Knock(s, seat, rnd.NextDouble));
                Assert.IsFalse(PartyRules.Knock(s, seat, rnd.NextDouble), "loại một người hai lần");
                Assert.AreEqual(8 - seat, PartyRules.RankOf(s, seat));
                seen.Add(s.Game);
            }
            Assert.IsFalse(PartyRules.NextRound(s)); Assert.AreEqual(-1, s.NextGame);
            CollectionAssert.AreEqual(new[] { 5, 6, 7 }, s.Table);
            Assert.AreEqual(1, PartyRules.RankOf(s, 6));
        }

        [Test]
        public void EveryRoundGetsAGameThatFits()
        {
            var rnd = new Random(9); var games = new HashSet<int>();
            for (int k = 0; k < 2000; k++)
            {
                int people = 2 + k % 7, pick = 1 + k % 3;
                var s = PartyRules.Create(people, pick, 1 + rnd.Next(8), rnd.NextDouble);
                int rounds = s.Rounds;
                while (PartyRules.NextRound(s))
                {
                    Assert.IsTrue(PartyGames.Find(s.Game).Fits(s.AliveCount));
                    games.Add(s.Game);
                    PartyRules.Knock(s, s.Table[rnd.Next(s.AliveCount)], rnd.NextDouble);
                }
                Assert.AreEqual(rounds, s.Round, "chơi không đủ số màn đã chọn");
                Assert.AreEqual(people - rounds, s.AliveCount);
            }
            Assert.AreEqual(PartyGames.All.Length, games.Count);
        }
    }
}
