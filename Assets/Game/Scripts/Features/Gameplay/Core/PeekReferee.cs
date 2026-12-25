// Trọng tài của Thò thụt: gọi quản trò ra chiêu, chốt từng lượt, điều khiển bot và báo từng việc xảy ra. Không tự đọc giờ, giống BombReferee.
// Người chơi tự đo từ lúc lượt hiện ra trên máy của họ nên mạng chậm không bị thiệt; trọng tài chỉ tin trễ tối đa SlackMs.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Features.Gameplay.Core
{
    public class PeekReferee
    {
        struct BotPress { public int Seat, Ms; public PeekAct Act; }

        readonly Func<double> _rng;
        readonly Func<int, bool> _isBot;
        readonly int _level;
        readonly double[] _hand;
        readonly PeekTrickster _boss;
        readonly List<BotPress> _bots = new List<BotPress>();
        PeekCue _next;
        long _nextAt, _cueAt;
        bool _started;

        public PeekState State { get; }

        /// <summary>Quản trò ra một lượt.</summary>
        public event Action<PeekCue> Cued;
        /// <summary>Một người vừa bấm: ghế, bấm gì. Đúng hay sai thì đợi chốt lượt.</summary>
        public event Action<int, PeekAct> Pressed;
        /// <summary>Chốt lượt: ai vừa mất mạng. Số mạng còn lại nằm ở State.Lives.</summary>
        public event Action<bool[]> Closed;
        /// <summary>Xong màn: ghế bị loại.</summary>
        public event Action<int> Finished;

        public PeekReferee(IList<PlayerInfo> players, PeekConfig cfg, Func<int, bool> isBot, int level, Func<double> rng)
        {
            State = PeekRules.Create(players, cfg);
            _isBot = isBot; _level = level; _rng = rng;
            _hand = players.Select(_ => rng()).ToArray();
            _boss = new PeekTrickster(State.Cfg, rng);
        }

        public void Start(long now) { _started = true; _next = _boss.Next(0); _nextAt = now + State.Cfg.ReadyMs; }

        /// <summary>Người chơi báo đã bấm.</summary>
        /// <param name="cue">Bấm cho lượt nào: tin tới trễ của lượt trước thì bỏ.</param>
        /// <param name="ms">Bấm lúc nào, tính từ lúc lượt hiện ra trên máy họ.</param>
        public bool Press(int seat, int cue, PeekAct act, int ms, long now)
        {
            Tick(now);
            if (State.Cue == null || State.Cue.Index != cue || (act != PeekAct.Out && act != PeekAct.In)) return false;
            int elapsed = (int)(now - _cueAt);
            return Do(seat, act, Math.Max(Math.Max(0, elapsed - State.Cfg.SlackMs), Math.Min(elapsed, ms)));
        }

        bool Do(int seat, PeekAct act, int ms)
        {
            if (!PeekRules.Press(State, seat, act, ms)) return false;
            Pressed?.Invoke(seat, act);
            return true;
        }

        /// <summary>Chạy mọi việc đã tới giờ, đúng thứ tự thời gian.</summary>
        public void Tick(long now)
        {
            while (_started && State.Phase == PeekPhase.Playing)
            {
                if (State.Cue == null)
                {
                    if (_nextAt > now) return;
                    Open();
                    continue;
                }
                int k = -1;
                for (int i = 0; i < _bots.Count; i++) if (k < 0 || _bots[i].Ms < _bots[k].Ms) k = i;
                long bot = k < 0 ? long.MaxValue : _cueAt + _bots[k].Ms;
                long close = _cueAt + State.Cue.EndMs + State.Cfg.SlackMs;
                // ai cũng bấm rồi thì chốt sớm, nhưng vẫn để kịp thấy động tác thật
                if (State.Answer.All(a => a != PeekAct.None)) close = Math.Min(close, Math.Max(_last, _cueAt + State.Cue.FeintMs + State.Cfg.ShowMs));
                if (Math.Min(bot, close) > now) return;
                if (bot <= close)
                {
                    var b = _bots[k];
                    _bots.RemoveAt(k);
                    _last = bot;
                    if (_isBot(b.Seat)) Do(b.Seat, b.Act, b.Ms);
                }
                else Close(close);
            }
        }

        long _last;   // lần bấm gần nhất, để không chốt lùi về trước nó

        void Open()
        {
            _cueAt = _last = _nextAt;
            PeekRules.Open(State, _next);
            _bots.Clear();
            for (int i = 0; i < State.Count; i++)
            {
                if (!_isBot(i)) continue;
                var (act, ms) = PeekBots.Plan(_level, _hand[i], _next, _rng);
                if (ms <= _next.EndMs) _bots.Add(new BotPress { Seat = i, Act = act, Ms = ms });
            }
            Cued?.Invoke(_next);
        }

        void Close(long t)
        {
            var wrong = PeekRules.Close(State, _rng);
            Closed?.Invoke(wrong);
            if (State.Phase == PeekPhase.Over) { Finished?.Invoke(State.Out); return; }
            _next = _boss.Next(State.Cues);
            _nextAt = t + _next.GapMs;
        }
    }
}
