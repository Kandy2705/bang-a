// Trọng tài của Đèn xanh đèn đỏ: đổi đèn, bắt người còn nhảy, điều khiển bot và báo từng việc xảy ra. Không tự đọc giờ, giống BombReferee.
// Người chơi bấm và thả trên máy của họ rồi gửi lên "lúc mấy giờ theo đồng hồ của màn"; trọng tài chờ thêm SlackMs mới bắt,
// nên thả nút kịp mà mạng chậm thì vẫn không bị oan.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public class LightReferee
    {
        struct BotMove { public long At; public int Seat; public bool Run; }

        readonly Func<double> _rng;
        readonly Func<int, bool> _isBot;
        readonly int _level;
        readonly double[] _hand;
        readonly List<BotMove> _bots = new List<BotMove>();
        long _start, _nextLight, _catchAt = long.MaxValue;
        bool _started, _opened;

        public LightState State { get; }
        LightConfig Cfg => State.Cfg;

        /// <summary>Đèn vừa đổi: màu, đổi lúc nào.</summary>
        public event Action<LightColor, long> Changed;
        /// <summary>Một người vừa nhảy hoặc vừa dừng: ghế, đang nhảy hay không, đang ở đâu.</summary>
        public event Action<int, bool, double> Moved;
        /// <summary>Bị đưa về vạch xuất phát.</summary>
        public event Action<int> Caught;
        /// <summary>Tới đích: ghế, hạng mấy (từ 1).</summary>
        public event Action<int, int> Arrived;
        /// <summary>Xong màn: ghế bị loại.</summary>
        public event Action<int> Finished;

        public LightReferee(IList<PlayerInfo> players, LightConfig cfg, Func<int, bool> isBot, int level, Func<double> rng)
        {
            State = LightRules.Create(players, cfg);
            _isBot = isBot; _level = level; _rng = rng;
            _hand = players.Select(_ => rng()).ToArray();
        }

        public void Start(long now) { _start = now; _started = true; State.LightAt = now; _nextLight = now + Cfg.ReadyMs; }

        /// <summary>Người chơi báo vừa nhảy hoặc vừa dừng.</summary>
        /// <param name="at">Lúc bấm, theo đồng hồ của màn trên máy họ. Chỉ tin trong khoảng SlackMs vừa qua.</param>
        public bool Move(int seat, bool run, long at, long now)
        {
            Tick(now);
            if (!_opened || !State.Racing(seat) || State.Running(seat) == run) return false;
            at = Math.Max(now - Cfg.SlackMs, Math.Min(now, at));
            Do(seat, run, run ? at : Math.Max(State.RunFrom[seat], at));
            return true;
        }

        bool RedCatches(long at) => State.Light == LightColor.Red && at > State.LightAt + Cfg.GraceMs;

        void Do(int seat, bool run, long at)
        {
            if (RedCatches(at)) { Catch(seat); return; }
            if (run) State.RunFrom[seat] = at; else LightRules.Stop(State, seat, at);
            Moved?.Invoke(seat, run, State.Pos[seat]);
        }

        void Catch(int seat) { LightRules.Catch(State, seat); Caught?.Invoke(seat); }

        /// <summary>Chạy mọi việc đã tới giờ, đúng thứ tự thời gian.</summary>
        public void Tick(long now)
        {
            while (_started && State.Phase == LightPhase.Playing)
            {
                int runner = -1, move = -1;
                long arrive = long.MaxValue;
                for (int i = 0; i < State.Count; i++)
                {
                    long at = LightRules.ArriveAt(State, i);
                    if (at < arrive && !RedCatches(at)) { arrive = at; runner = i; }   // tới đích sau khi đèn đỏ thì không tính, lát nữa bị bắt
                }
                for (int i = 0; i < _bots.Count; i++) if (move < 0 || _bots[i].At < _bots[move].At) move = i;
                long bot = move < 0 ? long.MaxValue : _bots[move].At, limit = _start + Cfg.LimitMs;
                long t = Math.Min(Math.Min(arrive, bot), Math.Min(Math.Min(_nextLight, _catchAt), limit));
                if (t > now) return;

                if (t == arrive)
                {
                    LightRules.Arrive(State, runner);
                    Arrived?.Invoke(runner, State.Arrived.Count);
                    if (State.Phase == LightPhase.Over) Finished?.Invoke(State.Out);
                }
                else if (t == bot)
                {
                    var m = _bots[move];
                    _bots.RemoveAt(move);
                    if (_isBot(m.Seat) && State.Racing(m.Seat) && State.Running(m.Seat) != m.Run) Do(m.Seat, m.Run, m.At);
                }
                else if (t == _catchAt)
                {
                    _catchAt = long.MaxValue;
                    for (int i = 0; i < State.Count; i++) if (State.Running(i)) Catch(i);
                }
                else if (t == limit)
                {
                    LightRules.TimeUp(State, t, _rng);
                    Finished?.Invoke(State.Out);
                }
                else Switch(t);
            }
        }

        void Switch(long t)
        {
            State.Light = LightRules.After(State.Light);
            State.LightAt = t;
            _opened = true;
            _nextLight = t + LightRules.LengthOf(Cfg, State.Light, _rng);
            if (State.Light == LightColor.Red) _catchAt = t + Cfg.GraceMs + Cfg.SlackMs;
            else
            {
                bool go = State.Light == LightColor.Green;
                if (go) _bots.Clear();
                for (int i = 0; i < State.Count; i++)
                    if (_isBot(i) && State.Racing(i))
                        _bots.Add(new BotMove { Seat = i, Run = go, At = t + (go ? LightBots.GoDelay(_level, _hand[i], _rng) : LightBots.StopDelay(_level, _hand[i], _rng)) });
                if (!go) _bots.RemoveAll(b => b.Run);   // chưa kịp nhảy mà đèn đã vàng thì thôi
            }
            Changed?.Invoke(State.Light, t);
        }
    }
}
