using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;
using UnityEngine;

namespace Game.Features.BangA
{
    /// <summary>
    /// Phần online của Bằng Á. Server chọn người bắn đầu, nhận lệnh bắn, chấm tiếng Á, tính điểm.
    /// Máy này chép lại các bước bằng chính Rules (Core) để hiện hình, và lấy điểm của server làm chuẩn.
    /// Chỗ ngồi theo đúng thứ tự trong bàn mà server gửi, giống nhau trên mọi máy.
    /// </summary>
    public partial class BangAGame
    {
        public override void OnMessage(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.Turn: OnTurn(m); break;
                case NetType.Bang: OnBang(m); break;
                case NetType.Press: OnPress(m); break;
                case NetType.Result: OnResult(m); break;
            }
        }

        /// <summary>Bản sao điểm server gửi, đủ một số cho mỗi ghế.</summary>
        int[] FromServer(int[] a)
        {
            var r = new int[State.Count];
            for (int i = 0; i < r.Length && a != null && i < a.Length; i++) r[i] = a[i];
            return r;
        }

        void OnTurn(NetMsg m)
        {
            if (Phase == EPhase.Intro) _tasks.Clear();   // máy nạp chậm, màn chọn người bắn đầu chưa chạy xong: bỏ qua phần còn lại
            if (State.Phase == Gameplay.Core.Phase.Result) Rules.NextTurn(State);
            State.Phase = Gameplay.Core.Phase.Aiming;
            State.Turn = m.turn;
            State.Target = -1;
            State.Presses.Clear();
            int shooter = m.shooter;
            State.Shooter = shooter;
            if (m.scores != null && m.scores.Length == State.Count)
            {
                State.Scores = FromServer(m.scores);
                for (int i = 0; i < State.Count; i++) _board.SetScore(i, State.Scores[i], false);
                UpdateScoreboard();
            }
            _board.AurasOff();
            if (!_gunPassing) _board.GiveGun(shooter, false);   // chưa kịp chuyền súng thì đưa thẳng
            _playUI.Hint("");
            int tid = ShowAiming();
            if (shooter != Me)
            {
                // người khác đang ngắm: súng lắc qua lại cho sinh động
                After(350, () => { if (tid == _turnId && !_firing) _board.Aim(Rules.RandomTarget(State, Rng), 260); });
                After(1500, () => { if (tid == _turnId && !_firing) _board.Aim(Rules.RandomTarget(State, Rng), 260); });
                After(3000, () => { if (tid == _turnId && !_firing) _board.Aim(Rules.RandomTarget(State, Rng), 260); });
            }
        }

        /// <summary>Bạn chọn bắn người này.</summary>
        public void Pick(int target)
        {
            if (Paused || Phase != EPhase.Aiming || State.Shooter != Me || _firing) return;
            if (target == Rules.BlockedTarget(State)) { _board.Float(target, "Đổi người!", Color.white, .17f); return; }   // lý do đang hiện ở dòng gợi ý
            _firing = true;
            _board.SetPickable(false, -1);
            _board.Aim(target, 180);
            Ctx.Send(new NetMsg(NetType.Shoot) { target = target });
        }

        void OnBang(NetMsg m)
        {
            if (State.Phase != Gameplay.Core.Phase.Aiming) { State.Phase = Gameplay.Core.Phase.Aiming; State.Target = -1; }
            State.Shooter = m.shooter;
            int target = m.target;
            if (target == Rules.BlockedTarget(State)) State.PairShots = 0;   // server là chuẩn: nó đã cho bắn thì vẫn hiện
            if (!Rules.Shoot(State, target)) return;
            State.WindowMs = m.windowMs;
            _firing = true;
            _iPressed = false;
            _board.SetPickable(false, -1);
            _board.Aim(target, 120);
            ShowBang(target);
            int tid = _turnId;
            After(State.WindowMs, () => { if (tid == _turnId && Phase == EPhase.Window) _board.Timer.Label("Đang chấm…"); });
        }

        /// <summary>Bạn bấm Á: báo server ngay (kèm thời điểm đo trên máy này), hiện hiệu ứng luôn cho nhanh tay.</summary>
        public void Press()
        {
            if (Paused || Ctx.Watching || Phase != EPhase.Window || _iPressed) return;
            int ms = Mathf.RoundToInt(_clock - _bangAt);
            _iPressed = true;
            Ctx.Send(new NetMsg(NetType.Aa) { ms = ms });
            if (ms > State.WindowMs) return;   // trễ rồi, server sẽ không tính
            ShowYell(Me, Rules.RoleOf(State, Me) == Role.Neighbor);
        }

        void OnPress(NetMsg m)
        {
            var r = Rules.PressA(State, m.seat, m.ms);
            if (r == null || m.seat == Me) return;   // tiếng Á của bạn đã hiện lúc bấm
            ShowYell(m.seat, r.Value.Correct);
        }

        void OnResult(NetMsg m)
        {
            if (State.Phase != Gameplay.Core.Phase.Window) return;
            var res = Rules.Resolve(State);
            // điểm của server là chuẩn
            res.After = FromServer(m.scores);
            State.Scores = (int[])res.After.Clone();
            res.Loser = State.Loser = m.seat; res.Tie = m.on;
            State.Phase = m.seat >= 0 ? Gameplay.Core.Phase.Over : Gameplay.Core.Phase.Result;
            ShowTurnResult(res);
        }
    }
}
