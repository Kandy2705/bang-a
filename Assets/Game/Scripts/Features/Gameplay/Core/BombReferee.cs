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
        long _landedAt, _botShieldAt = Never;
        readonly long[] _shieldEnd, _stunEnd;

        public BombState State { get; }

        /// <summary>Lúc vừa báo một việc: còn bao lâu nữa bom nổ (ms). Mọi máy đếm ngược theo số này.</summary>
        public int FuseLeftMs => _boomAt == Never ? 0 : (int)Math.Max(0, _boomAt - _now);

        /// <summary>Vòng mới: số vòng, người cầm đầu tiên, bao lâu nữa bom tới tay.</summary>
        public event Action<int, int, int> RoundStarted;
        /// <summary>Ném bom: từ ghế, tới ghế, bay bao lâu. Bounced cho biết đây là bom dội khiên.</summary>
        public event Action<int, int, int> Thrown;
        /// <summary>Lúc báo Thrown: bom vừa dội ra từ khiên, không phải được ném.</summary>
        public bool Bounced { get; private set; }
        /// <summary>Mở khiên: ghế, mở bao lâu.</summary>
        public event Action<int, int> ShieldOpened;
        /// <summary>Mở khiên hụt nên choáng: ghế, choáng bao lâu.</summary>
        public event Action<int, int> Stunned;
        public event Action<int> StageChanged;
        /// <summary>Bom nổ: ghế bị loại. Hết ván thì State.Phase là Over.</summary>
        public event Action<int> Exploded;

        public BombReferee(IList<PlayerInfo> players, BombConfig cfg, Func<int, bool> isBot, int level, Func<double> rng)
        {
            State = BombRules.Create(players, cfg);
            _shieldEnd = new long[State.Count]; _stunEnd = new long[State.Count];
            DropShields();
            _isBot = isBot; _level = level; _rng = rng;
        }

        public void Start(long now) => NextRound(now);

        void NextRound(long now)
        {
            _now = now;
            if (!BombRules.StartRound(State, _rng)) return;
            _botAt = _holdAt = Never;
            DropShields();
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
            Fly(from, to, now, false);
            return true;
        }

        void Fly(int from, int to, long now, bool bounced)
        {
            _botAt = _holdAt = Never;
            _landAt = now + State.Cfg.FlyMs;
            int plan = _isBot(to) && BombRules.CanShield(State, to) ? BombBots.PlanShield(State, _level, _rng) : -1;
            _botShieldAt = plan < 0 ? Never : now + plan;
            Bounced = bounced;
            Thrown?.Invoke(from, to, State.Cfg.FlyMs);
        }

        /* ---------- khiên ---------- */
        /// <summary>
        /// Người chơi mở khiên. <paramref name="incoming"/>: trên máy họ bom còn đang bay tới chỗ họ.
        /// Tin tới trễ vì mạng, bom ở đây đã chạm tay họ rồi, thì vẫn tính là đỡ được.
        /// </summary>
        public bool Shield(int seat, bool incoming, long now)
        {
            Tick(now);
            _now = now;
            if (incoming && State.Phase == BombPhase.Holding && State.Holder == seat && !State.Stun[seat] && now - _landedAt <= State.Cfg.ShieldLateMs) { Bounce(now); return true; }
            if (!BombRules.CanShield(State, seat)) return false;
            OpenShield(seat, now);
            return true;
        }

        void OpenShield(int seat, long now)
        {
            State.Shield[seat] = true;
            _shieldEnd[seat] = now + State.Cfg.ShieldMs;
            ShieldOpened?.Invoke(seat, State.Cfg.ShieldMs);
        }

        /// <summary>Khiên tắt mà chưa đỡ được gì.</summary>
        void Missed(int seat, long now)
        {
            State.Shield[seat] = false; _shieldEnd[seat] = Never;
            State.Stun[seat] = true; _stunEnd[seat] = now + State.Cfg.StunMs;
            Stunned?.Invoke(seat, State.Cfg.StunMs);
        }

        void Bounce(long now)
        {
            int seat = State.Holder, to = BombRules.Bounce(State, _rng);
            _shieldEnd[seat] = Never;
            if (_fuseDone) _boomAt = Never;   // đã hết giờ: rơi xuống tay ai thì nổ ở đó
            Fly(seat, to, now, true);
        }

        void DropShields()
        {
            BombRules.DropShields(State);
            for (int i = 0; i < State.Count; i++) _shieldEnd[i] = _stunEnd[i] = Never;
            _botShieldAt = Never;
        }

        static int Soonest(long[] times)
        {
            int best = 0;
            for (int i = 1; i < times.Length; i++) if (times[i] < times[best]) best = i;
            return best;
        }

        /// <summary>Người ở ghế này vừa rớt mạng, giờ là bot: nếu đang cầm bom thì bot ném thay.</summary>
        public void TakeOver(int seat, long now)
        {
            if (State.Phase == BombPhase.Holding && State.Holder == seat && _botAt == Never) PlanBot(now);
        }

        void PlanBot(long now)
        {
            if (_fuseDone || !_isBot(State.Holder)) return;
            _botAt = Math.Min(_botAt, now + BombBots.PlanDelay(_level, State.Stage, _rng));
            if (State.Stun[State.Holder]) _botAt = Math.Max(_botAt, _stunEnd[State.Holder] + 120);   // hết choáng mới ném được
        }

        /// <summary>Chạy mọi việc đã tới giờ, đúng thứ tự thời gian.</summary>
        public void Tick(long now)
        {
            while (true)
            {
                long t = Math.Min(Math.Min(Math.Min(_landAt, _worryAt), Math.Min(_dangerAt, _boomAt)), Math.Min(_botAt, Math.Min(_holdAt, _nextAt)));
                int shield = Soonest(_shieldEnd), stun = Soonest(_stunEnd);
                t = Math.Min(t, Math.Min(_botShieldAt, Math.Min(_shieldEnd[shield], _stunEnd[stun])));
                if (t == Never || t > now) return;
                _now = t;
                if (t == _landAt) Landed(t);   // xét trước khiên hết giờ: bom tới sát nút vẫn đỡ được
                else if (t == _shieldEnd[shield]) Missed(shield, t);
                else if (t == _stunEnd[stun]) { _stunEnd[stun] = Never; State.Stun[stun] = false; }
                else if (t == _botShieldAt) { _botShieldAt = Never; if (BombRules.CanShield(State, State.Holder)) OpenShield(State.Holder, t); }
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
            _landedAt = t; _botShieldAt = Never;
            BombRules.Land(State);
            if (State.Shield[State.Holder]) { Bounce(t); return; }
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
            DropShields();
            if (State.Phase == BombPhase.Boom) _nextAt = t + State.Cfg.BoomMs;
            Exploded?.Invoke(seat);
        }
    }
}
