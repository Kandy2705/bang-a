// Phần Bom chuyền tay của phòng chơi. Trọng tài (BombReferee) dùng chung file với Unity;
// ở đây chỉ đưa đồng hồ của phòng vào và gửi từng việc xảy ra cho mọi người.
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        BombReferee _bomb;

        void SetupBomb(NetMsg begin)
        {
            _bomb = new BombReferee(TablePlayers(), new BombConfig { MaxOut = 1 }, i => At(i).Bot, Bots.Levels.IndexOf(Level), Rng);
            _bomb.RoundStarted += (round, holder, ms) => Broadcast(new NetMsg(NetType.BombRound) { turn = round, seat = holder, ms = ms, left = _bomb.FuseLeftMs });
            _bomb.Thrown += (from, to, ms) => Broadcast(new NetMsg(NetType.Throw) { shooter = from, target = to, ms = ms, left = _bomb.FuseLeftMs, on = _bomb.Bounced });
            _bomb.ShieldOpened += (seat, ms) => Broadcast(new NetMsg(NetType.Shield) { seat = seat, ms = ms });
            _bomb.Stunned += (seat, ms) => Broadcast(new NetMsg(NetType.Stun) { seat = seat, ms = ms });
            _bomb.StageChanged += stage => Broadcast(new NetMsg(NetType.BombStage) { stage = stage, left = _bomb.FuseLeftMs });
            _bomb.Exploded += seat =>
            {
                Broadcast(new NetMsg(NetType.Boom) { seat = seat, on = true });
                EndRound(seat, null, NetConst.BoomOverMs);
            };
            After(begin.ms, () => _bomb.Start(_clock.ElapsedMilliseconds));
        }

        void TickBomb()
        {
            if (_bomb == null || Humans == 0) return;
            try { _bomb.Tick(_clock.ElapsedMilliseconds); } catch (Exception e) { Hub.Log($"Lỗi phòng {Code}: {e}"); _bomb = null; }
        }
    }
}
