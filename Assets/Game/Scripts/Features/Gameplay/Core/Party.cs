// Chơi theo màn: mỗi màn một trò bốc ngẫu nhiên, mỗi màn loại một người, chơi tới khi còn một người thắng. Thuần C#, dùng chung cho Unity và server.
// Luật riêng của từng trò nằm ở Rules (Bằng Á) và BombRules (Bom chuyền tay), TugRules (Kéo co), LightRules (Đèn xanh đèn đỏ), PeekRules (Thò thụt); ở đây chỉ lo ai còn chơi và màn sau chơi trò gì.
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
        /// <summary>Chỉ chơi được khi số người chẵn (chia hai đội).</summary>
        public readonly bool EvenOnly;
        /// <summary>Lớn hơn 0: hễ chơi được thì trò này trúng với tỉ lệ chừng đó, các trò khác chia nhau phần còn lại.</summary>
        public readonly double Share;
        public PartyGame(int id, string name, int min, int max, bool evenOnly = false, double share = 0) { Id = id; Name = name; Min = min; Max = max; EvenOnly = evenOnly; Share = share; }
        public int Bit => 1 << Id;
        public bool Fits(int people) => people >= Min && people <= Max && (!EvenOnly || people % 2 == 0);
    }

    public static class PartyGames
    {
        public const int BangA = 0, BombPass = 1, TugOfWar = 2, LightRace = 3, Peek = 4;

        public static readonly PartyGame[] All =
        {
            new PartyGame(BangA, "Bằng Á", new GameConfig().MinPlayers, new GameConfig().MaxPlayers),
            new PartyGame(BombPass, "Bom chuyền tay", new BombConfig().MinPlayers, new BombConfig().MaxPlayers),
            new PartyGame(TugOfWar, "Kéo co", new TugConfig().MinPlayers, new TugConfig().MaxPlayers, evenOnly: true, share: .6),
            new PartyGame(LightRace, "Đèn xanh đèn đỏ", new LightConfig().MinPlayers, new LightConfig().MaxPlayers),
            new PartyGame(Peek, "Thò thụt", new PeekConfig().MinPlayers, new PeekConfig().MaxPlayers),
        };

        public static PartyGame Find(int id) => Array.Find(All, g => g.Id == id);
    }

    public class PartyState
    {
        public bool[] Alive;
        public int Rounds;                // số màn sẽ chơi: số người trừ một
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
        public const int MinPeople = 2, MaxPeople = 8;

        /// <summary>
        /// Những trò ngần này người chơi được, lấy trong các trò đã chọn. Người vơi dần mà không trò đã chọn nào còn hợp
        /// (chỉ chọn Bằng Á, còn 3 người) thì lấy trò khác cho hợp, vì ván phải chơi tới người cuối cùng.
        /// </summary>
        public static List<PartyGame> Playable(int games, int people)
        {
            var fit = PartyGames.All.Where(g => g.Fits(people)).ToList();
            var chosen = fit.Where(g => (games & g.Bit) != 0).ToList();
            return chosen.Count > 0 ? chosen : fit;
        }

        public static PartyState Create(int people, int games, Func<double> rng)
        {
            if (people < MinPeople || people > MaxPeople) throw new ArgumentException($"Cần từ {MinPeople} tới {MaxPeople} người chơi");
            var s = new PartyState { Alive = Enumerable.Repeat(true, people).ToArray(), Games = games, Rounds = people - 1 };
            s.NextGame = Draw(s, rng);
            return s;
        }

        static int Draw(PartyState s, Func<double> rng)
        {
            var fit = s.Round >= s.Rounds || s.AliveCount < 2 ? new List<PartyGame>() : Playable(s.Games, s.AliveCount);
            return fit.Count == 0 ? -1 : Pick(fit, rng).Id;
        }

        /// <summary>Bốc một trò trong những trò chơi được.</summary>
        public static PartyGame Pick(IList<PartyGame> fit, Func<double> rng)
        {
            double r = rng();
            var hot = fit.FirstOrDefault(g => g.Share > 0);
            var rest = fit.Where(g => g != hot).ToList();
            if (hot != null)
            {
                if (rest.Count == 0 || r < hot.Share) return hot;
                r = (r - hot.Share) / (1 - hot.Share);
            }
            return rest[Math.Min(rest.Count - 1, (int)(r * rest.Count))];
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
