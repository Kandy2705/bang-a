// Chơi theo màn: giới thiệu trò, chơi, loại một người, sang màn sau, tới khi còn một người thắng.
// Người bị loại vẫn ở trong phòng: nhận đủ mọi tin và nói chuyện được, chỉ không có chỗ trong bàn (_table).
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        PartyState _party;
        /// <summary>Bàn của màn đang chơi: chỗ thứ i trong bàn là ghế nào trong phòng.</summary>
        List<int> _table = new();

        Seat At(int i) => _seats[_table[i]];
        bool InRound => _game != null || _bomb != null || _tug != null || _light != null || _peek != null;
        List<PlayerInfo> TablePlayers() => _table.Select((s, i) => new PlayerInfo(i.ToString(), _seats[s].Name)).ToList();

        void StartParty()
        {
            _epoch++;
            _timers.Clear();
            _paused = false; _clock.Start();
            _party = null; _table.Clear();
            _seats.RemoveAll(s => !s.Connected);   // chơi lại: bot cũ ra, lát nữa thêm bot mới
            _settings = Sanitize(_settings);
            while (_seats.Count < _settings.fillTo)
            {
                int ch = FreeCharacter(_rnd.Next(NetConst.CharacterNames.Length), null);
                _seats.Add(new Seat { Bot = true, Character = ch, Name = UniqueName(NetConst.CharacterNames[ch]) });
            }
            // Xáo chỗ ngồi để bot không luôn ngồi cuối.
            var order = _seats.OrderBy(_ => _rnd.Next()).ToList();
            _seats.Clear();
            _seats.AddRange(order);

            _party = PartyRules.Create(_seats.Count, _settings.games, Rng);
            _state = RoomState.Playing;
            Hub.Log($"Phòng {Code} bắt đầu: {_party.Rounds} màn, {_seats.Count} người, {_seats.Count(s => s.Bot)} bot");
            NextRound();
        }

        void NextRound()
        {
            _epoch++;
            if (!PartyRules.NextRound(_party)) { EndParty(); return; }
            _table = _party.Table;
            BroadcastRoom();
            var players = Players();
            var begin = new NetMsg(NetType.Begin)
            {
                round = _party.Round, rounds = _party.Rounds, game = _party.Game, settings = _settings, ms = NetConst.RoundIntroMs,
                table = _table.ToArray(), players = _table.Select(i => players[i]).ToArray(),
            };
            if (_party.Game == PartyGames.BombPass) SetupBomb(begin);
            else if (_party.Game == PartyGames.TugOfWar) SetupTug(begin);
            else if (_party.Game == PartyGames.LightRace) SetupLight(begin);
            else if (_party.Game == PartyGames.Peek) SetupPeek(begin);
            else SetupBangA(begin);
            Broadcast(begin);
        }

        /// <summary>Hết một màn: loại người ngồi chỗ này trong bàn, đợi máy khách diễn xong rồi báo kết quả.</summary>
        void EndRound(int at, int[] scores, int showMs)
        {
            _epoch++;
            _game = null; _bomb = null; _tug = null; _light = null; _peek = null;
            int seat = _table[at];
            PartyRules.Knock(_party, seat, Rng);
            Hub.Log($"Phòng {Code}: màn {_party.Round}/{_party.Rounds} {PartyGames.Find(_party.Game).Name}, {_seats[seat].Name} bị loại");
            After(showMs, () =>
            {
                int ms = _party.NextGame >= 0 ? NetConst.RoundEndMs : NetConst.LastRoundEndMs;
                BroadcastRoom();
                Broadcast(new NetMsg(NetType.RoundEnd)
                {
                    round = _party.Round, rounds = _party.Rounds, game = _party.Game, next = _party.NextGame, seat = seat, rank = PartyRules.RankOf(_party, seat),
                    table = _table.ToArray(), scores = scores ?? new int[0], ms = ms,
                });
                After(ms, NextRound);
            });
        }

        void EndParty()
        {
            _state = RoomState.Over;
            _table = _party.Table;
            var players = Players();
            Hub.Log($"Phòng {Code}: thắng {string.Join(", ", _table.Select(i => _seats[i].Name))}");
            BroadcastRoom();
            Broadcast(new NetMsg(NetType.PartyEnd) { round = _party.Round, rounds = _party.Rounds, table = _table.ToArray(), players = _table.Select(i => players[i]).ToArray() });
        }

        /// <summary>Server sắp thay bản mới: chơi nốt màn này rồi dừng, những người còn lại cùng thắng.</summary>
        public void WrapUp()
        {
            if (_party == null || _party.Rounds == _party.Round) return;
            _party.Rounds = Math.Max(1, _party.Round);
            _party.NextGame = -1;
        }
    }
}
