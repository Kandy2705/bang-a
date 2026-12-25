// Phần Đèn xanh đèn đỏ của phòng chơi. Trọng tài (LightReferee) dùng chung file với Unity;
// ở đây chỉ đưa đồng hồ của phòng vào và gửi từng việc xảy ra cho mọi người. Ai rớt mạng thì bot nhảy thay từ đèn xanh kế.
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        LightReferee _light;
        long _lightStart;   // màn bắt đầu lúc nào theo đồng hồ của phòng

        void SetupLight(NetMsg begin)
        {
            var light = _light = new LightReferee(TablePlayers(), new LightConfig(), i => At(i).Bot, Bots.Levels.IndexOf(Level), Rng);
            var s = light.State;
            light.Changed += (color, at) => Broadcast(new NetMsg(NetType.Light) { stage = (int)color, ms = (int)(at - _lightStart) });
            light.Moved += (seat, run, pos) => Broadcast(new NetMsg(NetType.Run) { seat = seat, on = run, left = (int)Math.Round(pos * 100000), ms = run ? (int)(s.RunFrom[seat] - _lightStart) : 0 });
            light.Caught += seat => Broadcast(new NetMsg(NetType.LightBack) { seat = seat });
            light.Arrived += (seat, rank) => Broadcast(new NetMsg(NetType.LightGoal) { seat = seat, rank = rank });
            light.Finished += seat =>
            {
                Broadcast(new NetMsg(NetType.LightEnd) { seat = seat });
                EndRound(seat, null, NetConst.LightOverMs);
            };
            After(begin.ms, () =>
            {
                _lightStart = _clock.ElapsedMilliseconds;
                light.Start(_lightStart);
                Broadcast(new NetMsg(NetType.LightStart));
            });
        }

        void TickLight()
        {
            if (_light == null || Humans == 0) return;
            try { _light.Tick(_clock.ElapsedMilliseconds); } catch (Exception e) { Hub.Log($"Lỗi phòng {Code}: {e}"); _light = null; }
        }
    }
}
