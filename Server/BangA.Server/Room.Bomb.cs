// Phần phòng chơi khi chủ phòng chọn Bom chuyền tay. Trọng tài (BombReferee) dùng chung file với Unity;
// ở đây chỉ đưa đồng hồ của phòng vào và gửi từng việc xảy ra cho mọi người.
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        BombReferee _bomb;

        void StartBomb()
        {
            _state = RoomState.Playing;
            _epoch++;
            _game = null;
            _clock.Start();
            _bomb = new BombReferee(_seats.Select((s, i) => new PlayerInfo(i.ToString(), s.Name)).ToList(), new BombConfig(), i => _seats[i].Bot, _settings.level, Rng);
            _bomb.RoundStarted += (round, holder, ms) => Broadcast(new NetMsg(NetType.BombRound) { turn = round, seat = holder, ms = ms });
            _bomb.Thrown += (from, to, ms) => Broadcast(new NetMsg(NetType.Throw) { shooter = from, target = to, ms = ms });
            _bomb.StageChanged += stage => Broadcast(new NetMsg(NetType.BombStage) { stage = stage });
            _bomb.Exploded += OnBoom;
            Hub.Log($"Phòng {Code} bắt đầu Bom chuyền tay: {_seats.Count} ghế, {_seats.Count(s => s.Bot)} bot");

            BroadcastRoom();
            Broadcast(new NetMsg(NetType.Begin) { players = Players(), settings = _settings });
            _bomb.Start(_clock.ElapsedMilliseconds);
        }

        void OnBoom(int seat)
        {
            var s = _bomb.State;
            Broadcast(new NetMsg(NetType.Boom) { seat = seat, turn = s.Round, winner = s.Winner });
            if (s.Phase != BombPhase.Over) return;
            _state = RoomState.Over;
            Hub.Log($"Phòng {Code}: {_seats[s.Winner].Name} thắng Bom chuyền tay");
            BroadcastRoom();
        }

        void TickBomb()
        {
            if (_bomb == null || Humans == 0) return;
            try { _bomb.Tick(_clock.ElapsedMilliseconds); } catch (Exception e) { Hub.Log($"Lỗi phòng {Code}: {e}"); _bomb = null; }
        }
    }
}
