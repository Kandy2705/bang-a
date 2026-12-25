// Phần Kéo co của phòng chơi. Trọng tài (TugReferee) dùng chung file với Unity;
// ở đây chỉ đưa đồng hồ của phòng vào và gửi từng việc xảy ra cho mọi người. Ai rớt mạng thì bot bấm thay từ nhịp kế.
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        TugReferee _tug;

        void SetupTug(NetMsg begin)
        {
            var tug = _tug = new TugReferee(TablePlayers(), new TugConfig(), i => At(i).Bot, Bots.Levels.IndexOf(Level), Rng);
            long start = 0;
            begin.scores = tug.State.Team;
            tug.Judged += (seat, beat, grade) => Broadcast(new NetMsg(NetType.TugHit) { seat = seat, turn = beat, stage = (int)grade });
            tug.BeatClosed += (beat, rope) => Broadcast(new NetMsg(NetType.TugBeat) { turn = beat, left = (int)Math.Round(rope * 1000), ms = (int)(_clock.ElapsedMilliseconds - start) });
            tug.Finished += (team, seat) =>
            {
                Broadcast(new NetMsg(NetType.TugEnd) { shooter = team, seat = seat });
                EndRound(seat, null, NetConst.TugOverMs);
            };
            After(begin.ms, () =>
            {
                start = _clock.ElapsedMilliseconds;
                tug.Start(start);
                Broadcast(new NetMsg(NetType.TugStart));
            });
        }

        void TickTug()
        {
            if (_tug == null || Humans == 0) return;
            try { _tug.Tick(_clock.ElapsedMilliseconds); } catch (Exception e) { Hub.Log($"Lỗi phòng {Code}: {e}"); _tug = null; }
        }
    }
}
