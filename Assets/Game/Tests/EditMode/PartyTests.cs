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
        public void Playable_FallsBackWhenChosenGamesDoNotFit()
        {
            int[] Ids(int games, int people) => PartyRules.Playable(games, people).Select(g => g.Id).ToArray();
            CollectionAssert.AreEqual(new[] { PartyGames.BangA, PartyGames.BombPass }, Ids(A | B, 8));
            CollectionAssert.AreEqual(new[] { PartyGames.BangA }, Ids(A, 4));
            CollectionAssert.AreEqual(new[] { PartyGames.BombPass, PartyGames.LightRace, PartyGames.Peek }, Ids(A, 3), "Bằng Á cần ít nhất 4 người, còn 3 thì chơi trò khác cho hợp");
            CollectionAssert.AreEqual(new[] { PartyGames.BombPass }, Ids(B, 8));
            for (int people = PartyRules.MinPeople; people <= PartyRules.MaxPeople; people++)
                for (int games = 0; games < 1 << PartyGames.All.Length; games++) Assert.IsNotEmpty(PartyRules.Playable(games, people));
        }

        [Test]
        public void EightPeople_SevenRounds_OneWinner()
        {
            var rnd = new Random(5);
            var s = PartyRules.Create(8, A | B, rnd.NextDouble);
            Assert.AreEqual(7, s.Rounds);
            for (int seat = 0; seat < 7; seat++)
            {
                int announced = s.NextGame;
                Assert.IsTrue(PartyRules.NextRound(s));
                Assert.AreEqual(announced, s.Game); Assert.AreEqual(seat + 1, s.Round);
                Assert.IsTrue(PartyRules.Knock(s, seat, rnd.NextDouble));
                Assert.IsFalse(PartyRules.Knock(s, seat, rnd.NextDouble), "loại một người hai lần");
                Assert.AreEqual(8 - seat, PartyRules.RankOf(s, seat));
            }
            Assert.IsFalse(PartyRules.NextRound(s)); Assert.AreEqual(-1, s.NextGame);
            CollectionAssert.AreEqual(new[] { 7 }, s.Table);
            Assert.AreEqual(1, PartyRules.RankOf(s, 7));
        }

        [Test]
        public void AnyChoice_PlaysToOneWinner()
        {
            var rnd = new Random(9); var games = new HashSet<int>();
            for (int k = 0; k < 2000; k++)
            {
                int people = 2 + k % 7, pick = k % (1 << PartyGames.All.Length);
                var s = PartyRules.Create(people, pick, rnd.NextDouble);
                while (PartyRules.NextRound(s))
                {
                    var g = PartyGames.Find(s.Game);
                    Assert.IsTrue(g.Fits(s.AliveCount));
                    if (pick != 0 && PartyGames.All.Any(x => (pick & x.Bit) != 0 && x.Fits(s.AliveCount))) Assert.AreNotEqual(0, pick & g.Bit, "bốc trò không được chọn");
                    games.Add(s.Game);
                    PartyRules.Knock(s, s.Table[rnd.Next(s.AliveCount)], rnd.NextDouble);
                }
                Assert.AreEqual(people - 1, s.Round);
                Assert.AreEqual(1, s.AliveCount);
            }
            Assert.AreEqual(PartyGames.All.Length, games.Count);
        }
    }
}
