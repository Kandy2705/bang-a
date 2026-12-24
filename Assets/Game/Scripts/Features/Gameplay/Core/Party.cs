// Chơi theo màn: mỗi màn một trò, mỗi màn loại một người. Thuần C#, dùng chung cho Unity và server.
// Luật riêng của từng trò nằm ở Rules (Bằng Á) và BombRules (Bom chuyền tay); ở đây chỉ lo ai còn chơi và màn sau chơi trò gì.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    /// <summary>Một trò và số người chơi được. Bên Unity số này nằm ở MiniGameSO, có test giữ cho hai bên khớp nhau.</summary>
    public class PartyGame
    {
        public readonly int Id, Min, Max;
        public readonly string Name;
        public PartyGame(int id, string name, int min, int max) { Id = id; Name = name; Min = min; Max = max; }
        public int Bit => 1 << Id;
        public bool Fits(int people) => people >= Min && people <= Max;
    }

    public static class PartyGames
    {
        public const int BangA = 0, BombPass = 1;

        public static readonly PartyGame[] All =
        {
            new PartyGame(BangA, "Bằng Á", new GameConfig().MinPlayers, new GameConfig().MaxPlayers),
            new PartyGame(BombPass, "Bom chuyền tay", new BombConfig().MinPlayers, new BombConfig().MaxPlayers),
        };

        public static PartyGame Find(int id) => Array.Find(All, g => g.Id == id);
    }

    public class PartyState
    {
        public bool[] Alive;
        public int Rounds;                // số màn sẽ chơi
        public int Round;                 // màn đang chơi, từ 1
        public int Game = -1;             // trò của màn này
        public int NextGame = -1;         // trò của màn sau, bốc sẵn để báo trước; -1 là không còn màn nào
        public int Games;                 // các trò được chọn, mỗi trò một bit
        public readonly List<int> OutOrder = new List<int>();   // ghế bị loại, ai trước đứng trước
        public int AliveCount => Alive.Count(a => a);
        public List<int> Table => Enumerable.Range(0, Alive.Length).Where(i => Alive[i]).ToList();
    }

    public static class PartyRules
    {
        public const int MinPeople = 2, MaxPeople = 8, MaxRoundsEver = MaxPeople - 1;

        /// <summary>Những trò đã chọn mà ngần này người chơi được.</summary>
        public static List<PartyGame> Playable(int games, int people) => PartyGames.All.Where(g => (games & g.Bit) != 0 && g.Fits(people)).ToList();

        /// <summary>Chơi được nhiều nhất mấy màn: mỗi màn bớt một người, tới khi còn một người hoặc không còn trò nào đủ người.</summary>
        public static int MaxRounds(int games, int people)
        {
            int n = 0;
            for (int p = people; p > 1 && Playable(games, p).Count > 0; p--) n++;
            return n;
        }

        /// <summary>Sửa lựa chọn cho chơi được: chưa chọn trò nào hợp số người thì chọn hết những trò hợp, số màn không quá mức nhiều nhất.</summary>
        public static void Fix(int people, ref int games, ref int rounds)
        {
            if (Playable(games, people).Count == 0) foreach (var g in PartyGames.All) if (g.Fits(people)) games |= g.Bit;
            rounds = Math.Max(1, Math.Min(rounds, MaxRounds(games, people)));
        }

        public static PartyState Create(int people, int games, int rounds, Func<double> rng)
        {
            if (people < MinPeople || people > MaxPeople) throw new ArgumentException($"Cần từ {MinPeople} tới {MaxPeople} người chơi");
            Fix(people, ref games, ref rounds);
            var s = new PartyState { Alive = Enumerable.Repeat(true, people).ToArray(), Games = games, Rounds = rounds };
            s.NextGame = Draw(s, rng);
            return s;
        }

        static int Draw(PartyState s, Func<double> rng)
        {
            var fit = s.Round >= s.Rounds || s.AliveCount < 2 ? new List<PartyGame>() : Playable(s.Games, s.AliveCount);
            return fit.Count == 0 ? -1 : fit[Math.Min(fit.Count - 1, (int)(rng() * fit.Count))].Id;
        }

        /// <summary>Sang màn sau. False nếu đã hết màn.</summary>
        public static bool NextRound(PartyState s)
        {
            if (s.NextGame < 0) return false;
            s.Round++;
            s.Game = s.NextGame;
            s.NextGame = -1;
            return true;
        }

        /// <summary>Hết một màn: loại người này và bốc luôn trò của màn sau.</summary>
        public static bool Knock(PartyState s, int seat, Func<double> rng)
        {
            if (seat < 0 || seat >= s.Alive.Length || !s.Alive[seat]) return false;
            s.Alive[seat] = false;
            s.OutOrder.Add(seat);
            s.NextGame = Draw(s, rng);
            return true;
        }

        /// <summary>Hạng của người bị loại: người ra đầu tiên đứng cuối. Còn trụ thì cùng hạng nhất.</summary>
        public static int RankOf(PartyState s, int seat)
        {
            int k = s.OutOrder.IndexOf(seat);
            return k < 0 ? 1 : s.Alive.Length - k;
        }
    }
}
