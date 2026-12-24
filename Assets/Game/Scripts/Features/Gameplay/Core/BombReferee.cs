// Trọng tài của Bom chuyền tay: giữ đồng hồ bom, điều khiển bot và báo từng việc xảy ra.
// Không tự đọc giờ: bên gọi đưa vào số ms (server dùng đồng hồ của phòng, chơi thử trong Unity dùng Time),
// nên tạm dừng chỉ cần thôi gọi Tick, và kiểm tra tự động chạy cả ván trong chớp mắt.
using System;
using System.Collections.Generic;

namespace Game.Features.Gameplay.Core
{
    public class BombReferee
    {
        const long Never = long.MaxValue;

        readonly Func<double> _rng;
        readonly Func<int, bool> _isBot;
        readonly int _level;
        long _landAt = Never, _worryAt = Never, _dangerAt = Never, _boomAt = Never, _botAt = Never, _holdAt = Never, _nextAt = Never;
        bool _fuseDone;   // hết giờ lúc bom đang bay
        long _now;        // giờ của việc đang xử lý

        public BombState State { get; }

        /// <summary>Lúc vừa báo một việc: còn bao lâu nữa bom nổ (ms). Mọi máy đếm ngược theo số này.</summary>
        public int FuseLeftMs => _boomAt == Never ? 0 : (int)Math.Max(0, _boomAt - _now);

        /// <summary>Vòng mới: số vòng, người cầm đầu tiên, bao lâu nữa bom tới tay.</summary>
        public event Action<int, int, int> RoundStarted;
        /// <summary>Ném bom: từ ghế, tới ghế, bay bao lâu.</summary>
        public event Action<int, int, int> Thrown;
        public event Action<int> StageChanged;
        /// <summary>Bom nổ: ghế bị loại. Hết ván thì State.Phase là Over.</summary>
        public event Action<int> Exploded;

        public BombReferee(IList<PlayerInfo> players, BombConfig cfg, Func<int, bool> isBot, int level, Func<double> rng)
        {
            State = BombRules.Create(players, cfg);
            _isBot = isBot; _level = level; _rng = rng;
        }

        public void Start(long now) => NextRound(now);

        void NextRound(long now)
        {
            _now = now;
            if (!BombRules.StartRound(State, _rng)) return;
            _botAt = _holdAt = Never;
            _fuseDone = false;
            int ready = State.Round == 1 ? State.Cfg.FirstReadyMs : State.Cfg.ReadyMs;
            _landAt = now + ready;
            var f = BombRules.PlanFuse(State, _rng);
            _worryAt = _landAt + f.WorryMs; _dangerAt = _landAt + f.DangerMs; _boomAt = _landAt + f.BoomMs;
            RoundStarted?.Invoke(State.Round, State.Holder, ready);
        }

        /// <summary>
        /// Người chơi ném. Máy họ có thể thấy bom tới tay sớm hơn đồng hồ ở đây một chút,
        /// nên bom sắp rơi tới tay mà họ đã ném thì vẫn nhận.
        /// </summary>
        public bool Throw(int from, int to, long now)
        {
            Tick(now);
            _now = now;
            if (from == State.Holder && _landAt != Never && _landAt - now <= State.Cfg.EarlyThrowMs) Landed(now);
            return Toss(from, to, now);
        }

        bool Toss(int from, int to, long now)
        {
            if (_fuseDone || !BombRules.Throw(State, from, to)) return false;
            _botAt = _holdAt = Never;
            _landAt = now + State.Cfg.FlyMs;
            Thrown?.Invoke(from, to, State.Cfg.FlyMs);
            return true;
        }

        /// <summary>Người ở ghế này vừa rớt mạng, giờ là bot: nếu đang cầm bom thì bot ném thay.</summary>
        public void TakeOver(int seat, long now)
        {
            if (State.Phase == BombPhase.Holding && State.Holder == seat && _botAt == Never) PlanBot(now);
        }

        void PlanBot(long now)
        {
            if (!_fuseDone && _isBot(State.Holder)) _botAt = Math.Min(_botAt, now + BombBots.PlanDelay(_level, State.Stage, _rng));
        }

        /// <summary>Chạy mọi việc đã tới giờ, đúng thứ tự thời gian.</summary>
        public void Tick(long now)
        {
            while (true)
            {
                long t = Math.Min(Math.Min(Math.Min(_landAt, _worryAt), Math.Min(_dangerAt, _boomAt)), Math.Min(_botAt, Math.Min(_holdAt, _nextAt)));
                if (t == Never || t > now) return;
                _now = t;
                if (t == _landAt) Landed(t);
                else if (t == _worryAt) { _worryAt = Never; Stage(BombStage.Worry, t); }
                else if (t == _dangerAt) { _dangerAt = Never; Stage(BombStage.Danger, t); }
                else if (t == _boomAt) Boom(t);
                else if (t == _botAt) { _botAt = Never; Toss(State.Holder, BombBots.PlanTarget(State, _rng), t); }
                else if (t == _holdAt) { _holdAt = Never; Toss(State.Holder, BombRules.RandomTarget(State, _rng), t); }
                else { _nextAt = Never; NextRound(t); }
            }
        }

        void Landed(long t)
        {
            _landAt = Never;
            BombRules.Land(State);
            if (_fuseDone) { _boomAt = t + State.Cfg.LateBoomMs; return; }
            if (State.Cfg.HoldMs > 0) _holdAt = t + State.Cfg.HoldMs;
            PlanBot(t);
        }

        void Stage(int stage, long t)
        {
            State.Stage = stage;
            StageChanged?.Invoke(stage);
            if (State.Phase == BombPhase.Holding) PlanBot(t);   // bom đổi mặt thì bot cuống lên
        }

        void Boom(long t)
        {
            _boomAt = Never;
            if (State.Phase == BombPhase.Flying) { _fuseDone = true; return; }   // chờ rơi tới tay người nhận
            _botAt = _holdAt = Never;
            int seat = BombRules.Explode(State);
            if (seat < 0) return;
            if (State.Phase == BombPhase.Boom) _nextAt = t + State.Cfg.BoomMs;
            Exploded?.Invoke(seat);
        }
    }
}
