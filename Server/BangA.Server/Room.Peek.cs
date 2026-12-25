// Phần Thò thụt của phòng chơi. Trọng tài (PeekReferee) dùng chung file với Unity;
// ở đây chỉ đưa đồng hồ của phòng vào và gửi từng việc xảy ra cho mọi người. Ai rớt mạng thì bot bấm thay từ lượt kế.
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        PeekReferee _peek;

        void SetupPeek(NetMsg begin)
        {
            var peek = _peek = new PeekReferee(TablePlayers(), new PeekConfig(), i => At(i).Bot, Bots.Levels.IndexOf(Level), Rng);
            var s = peek.State;
            peek.Cued += c => Broadcast(new NetMsg(NetType.PeekCue) { turn = c.Index, stage = (int)c.Act, target = (int)c.Feint, left = c.FeintMs, shooter = (int)c.Say, ms = c.SayMs, windowMs = c.WindowMs });
            peek.Pressed += (seat, act) => Broadcast(new NetMsg(NetType.PeekPress) { seat = seat, turn = s.Cue.Index, stage = (int)act });
            peek.Closed += wrong => Broadcast(new NetMsg(NetType.PeekClose) { turn = s.Cues - 1, scores = s.Lives.ToArray() });
            peek.Finished += seat =>
            {
                Broadcast(new NetMsg(NetType.PeekEnd) { seat = seat });
                EndRound(seat, null, NetConst.PeekOverMs);
            };
            After(begin.ms, () => peek.Start(_clock.ElapsedMilliseconds));
        }

        void TickPeek()
        {
            if (_peek == null || Humans == 0) return;
            try { _peek.Tick(_clock.ElapsedMilliseconds); } catch (Exception e) { Hub.Log($"Lỗi phòng {Code}: {e}"); _peek = null; }
        }
    }
}
