// Trọng tài của Kéo co: giữ nhịp, điều khiển bot và báo từng việc xảy ra. Không tự đọc giờ, giống BombReferee.
// Người chơi bấm theo nhịp trên máy của họ và gửi lên "nhịp mấy, lệch bao nhiêu", nên mạng chậm không làm họ bị tính lệch nhịp.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public class TugReferee
    {
        struct BotHit { public long At; public int Seat, Beat, Offset; }

        readonly Func<double> _rng;
        readonly Func<int, bool> _isBot;
        readonly int _level;
        readonly double[] _hand;
        readonly long[] _beatAt;
        readonly List<BotHit> _bots = new List<BotHit>();
        readonly int _lead;      // tính trước cho bot sớm hơn nhịp chừng này
        long _start;
        int _planned;
        bool _started;

        public TugState State { get; }

        /// <summary>Một người vừa bấm: ghế, nhịp, trúng tới đâu.</summary>
        public event Action<int, int, TugGrade> Judged;
        /// <summary>Chốt một nhịp: nhịp, dây đang ở đâu (-1 tới 1).</summary>
        public event Action<int, double> BeatClosed;
        /// <summary>Xong màn: đội thắng, ghế bị loại.</summary>
        public event Action<int, int> Finished;

        public TugReferee(IList<PlayerInfo> players, TugConfig cfg, Func<int, bool> isBot, int level, Func<double> rng)
        {
            State = TugRules.Create(players, rng, cfg);
            _isBot = isBot; _level = level; _rng = rng;
            _hand = players.Select(_ => rng()).ToArray();
            _beatAt = Enumerable.Range(0, State.Cfg.MaxBeats).Select(b => (long)TugRules.BeatAt(State.Cfg, b)).ToArray();
            _lead = State.Cfg.LastGapMs / 2;
        }

        public void Start(long now) { _start = now; _started = true; }

        /// <summary>Người chơi báo đã bấm. Nhịp chưa tới, đã chốt hoặc đã bấm rồi thì không nhận.</summary>
        public bool Hit(int seat, int beat, int offsetMs, long now)
        {
            Tick(now);
            if (!_started || !TugRules.CanHit(State, seat, beat)) return false;
            if (Math.Abs((long)offsetMs) > State.Cfg.FirstGapMs || now < _start + _beatAt[beat] + offsetMs - State.Cfg.ClockSlackMs) return false;
            Judge(seat, beat, offsetMs);
            return true;
        }

        void Judge(int seat, int beat, int offsetMs)
        {
            var g = TugRules.Hit(State, seat, beat, offsetMs);
            if (g != TugGrade.None) Judged?.Invoke(seat, beat, g);
        }

        long CloseAt(int beat) => _start + _beatAt[beat] + State.Cfg.GoodMs + State.Cfg.LateMs;

        /// <summary>Chạy mọi việc đã tới giờ, đúng thứ tự thời gian.</summary>
        public void Tick(long now)
        {
            while (_started && State.Phase == TugPhase.Playing)
            {
                long plan = _planned < State.Cfg.MaxBeats ? _start + _beatAt[_planned] - _lead : long.MaxValue, close = CloseAt(State.Beat);
                int next = -1;
                for (int i = 0; i < _bots.Count; i++) if (next < 0 || _bots[i].At < _bots[next].At) next = i;
                long bot = next < 0 ? long.MaxValue : _bots[next].At, t = Math.Min(plan, Math.Min(bot, close));

                // mọi người bấm xong rồi thì chốt luôn khi qua nhịp, khỏi chờ hết giờ
                long beat = _start + _beatAt[State.Beat] + State.Cfg.GoodMs;
                if (now >= beat && beat <= t && State.Grades[State.Beat].All(g => g != TugGrade.None)) { Close(); continue; }
                if (t > now) return;
                if (t == plan) PlanBots(_planned++);
                else if (t == bot) { var h = _bots[next]; _bots.RemoveAt(next); if (_isBot(h.Seat)) Judge(h.Seat, h.Beat, h.Offset); }
                else Close();
            }
        }

        void PlanBots(int beat)
        {
            for (int i = 0; i < State.Count; i++)
            {
                if (!_isBot(i)) continue;
                int off = TugBots.PlanOffset(_level, _hand[i], _rng);
                if (off != TugBots.Skip) _bots.Add(new BotHit { At = _start + _beatAt[beat] + off, Seat = i, Beat = beat, Offset = off });
            }
        }

        void Close()
        {
            int beat = State.Beat;
            TugRules.CloseBeat(State, _rng);
            BeatClosed?.Invoke(beat, State.Rope);
            if (State.Phase == TugPhase.Over) Finished?.Invoke(State.WinTeam, State.Out);
        }
    }
}
