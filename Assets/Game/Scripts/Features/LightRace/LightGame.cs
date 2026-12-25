using System;
using System.Collections;
using System.Linq;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Foundation.Tween;
using UnityEngine;

namespace Game.Features.LightRace
{
    /// <summary>
    /// Một màn Đèn xanh đèn đỏ trên máy này. Bạn bấm là nhảy ngay, rồi mới báo trọng tài "nhảy / dừng lúc mấy giờ theo đồng hồ của màn".
    /// Đồng hồ và đèn cùng trễ như nhau khi mạng chậm, nên thấy đèn đỏ mà dừng kịp thì trọng tài cũng tính là kịp.
    /// Trọng tài là server, hoặc LightDemo khi chơi thử. Gắn ở gốc prefab LightRaceUI, sống đúng một màn.
    /// </summary>
    [RequireComponent(typeof(LightUI))]
    public class LightGame : MiniGame
    {
        /// <summary>Trong tin, vị trí trên đường đua gửi bằng số nguyên: chừng này là cả đường.</summary>
        public const double PosScale = 100000;

        [Header("Tiếng riêng của trò này")]
        [SerializeField] AudioClip _greenSound;
        [SerializeField] AudioClip _yellowSound, _redSound, _hopSound, _backSound, _goalSound;

        LightUI _ui;
        LightState _s;
        double _clock;       // ms từ lúc bắt đầu màn
        bool _running, _over, _held, _opened;
        int _runs;           // bạn đã nhảy mấy lần, để biết lúc nào thôi nhắc phím

        public LightUI UI => _ui;
        public LightState State => _s;
        public override bool Playing => !_over;
        long Now => (long)_clock;
        int Me => Ctx.Me;

        public override IEnumerator Preload(MiniGameContext ctx)
        {
            foreach (var l in ctx.Players.Select(p => p.Look).Where(l => l != null).Distinct().Select(l => Resources.LoadAsync<LightPosesSO>(LightPosesSO.PathOf(l))).ToList()) yield return l;
        }

        protected override void OnBegin()
        {
            _s = LightRules.Create(Ctx.Players.Select((p, i) => new PlayerInfo(i.ToString(), p.Name)).ToList());
            _ui = GetComponent<LightUI>();
            _ui.PauseRequested += AskPause;
            _ui.Show();
            // đã nạp ở Preload nên lấy ra là có ngay
            _ui.Build(Ctx.Players.Select(p => (p.Name, p.Look, p.Look != null ? Resources.Load<LightPosesSO>(LightPosesSO.PathOf(p.Look)) : null)).ToList(), Me);
            if (!Ctx.Watching) _ui.Runners[Me].Landed += () => Ctx.Sfx.Play(_hopSound, .35f);
            _ui.SetRoom(Ctx.RoomText);
            _ui.SetRound(Ctx.RoundText.Length > 0 ? Ctx.RoundText : $"{_s.Count} người");
            _ui.SetWatching(Ctx.Watching);
        }

        void Update()
        {
            if (_ui == null || _over) return;
            bool racing = _s.Racing(Me), held = racing && (Controls.SpaceHeld || _ui.Held);
            _ui.ShowControls(Controls.Touch, racing && Controls.Touch, racing && !Controls.Touch && _runs < 3, held);
            if (!_running || Paused) { _held = held; return; }
            _clock += Time.unscaledDeltaTime * 1000;

            if (held && !_held) Run(true);
            else if (!held && racing && _s.Running(Me)) Run(false);
            _held = held;
            // vẫn còn nhảy khi đèn đỏ đã hiện đủ lâu: về đầu ngay, khỏi đợi trọng tài báo
            if (_s.Racing(Me) && _s.Running(Me) && LateRed && LightRules.ArriveAt(_s, Me) > _s.LightAt + _s.Cfg.GraceMs) Back(Me);

            for (int i = 0; i < _s.Count; i++) if (_s.Racing(i)) _ui.Runners[i].SetRun((float)LightRules.PosAt(_s, i, Now), _s.Running(i));
            MarkLast();
            _ui.ShowTime((int)Math.Ceiling((_s.Cfg.LimitMs - _clock) / 1000));
        }

        bool LateRed => _s.Light == LightColor.Red && Now > _s.LightAt + _s.Cfg.GraceMs;

        void Run(bool on)
        {
            if (!_opened || _s.Running(Me) == on) return;
            Ctx.Send(new NetMsg(NetType.Run) { on = on, ms = (int)Now });
            if (LateRed) { Back(Me); return; }
            if (on) { _s.RunFrom[Me] = Now; _runs++; } else LightRules.Stop(_s, Me, Now);
        }

        void Back(int seat)
        {
            LightRules.Catch(_s, seat);
            _ui.Runners[seat].FlyBack();
            Ctx.Sfx.Play(_backSound, seat == Me ? .8f : .3f);
        }

        /// <summary>Người đang xa đích nhất thì bảng tên đỏ. Còn sát nút nhau thì chưa đánh dấu ai.</summary>
        void MarkLast()
        {
            var left = Enumerable.Range(0, _s.Count).Where(_s.Racing).OrderBy(i => LightRules.PosAt(_s, i, Now)).ToList();
            int last = left.Count > 1 && LightRules.PosAt(_s, left[1], Now) - LightRules.PosAt(_s, left[0], Now) > .02 ? left[0] : -1;
            foreach (int i in left) _ui.Runners[i].SetLast(i == last);
        }

        public override void OnMessage(NetMsg m)
        {
            bool seat = m.seat >= 0 && _s != null && m.seat < _s.Count;
            switch (m.t)
            {
                case NetType.LightStart: _running = true; _clock = m.ms; break;
                case NetType.Light: OnLight((LightColor)m.stage, m.ms); break;
                case NetType.Run:
                    // máy bạn đã đổi ý trước khi tin này về tới thì bỏ, lát nữa có tin mới
                    if (!seat || !_s.Racing(m.seat) || m.seat == Me && _s.Running(Me) != m.on) break;
                    _s.Pos[m.seat] = m.left / PosScale;
                    _s.RunFrom[m.seat] = m.on ? m.ms : -1;
                    break;
                case NetType.LightBack:
                    if (!seat || !_s.Racing(m.seat) || m.seat == Me && _s.Pos[Me] <= 0 && !_s.Running(Me)) break;   // bạn thì đã tự về rồi
                    Back(m.seat);
                    break;
                case NetType.LightGoal:
                    if (!seat || _s.Arrived.Contains(m.seat)) break;
                    LightRules.Arrive(_s, m.seat);
                    _ui.Runners[m.seat].SetSafe(m.rank);
                    Ctx.Sfx.Play(_goalSound, m.seat == Me ? .8f : .3f);
                    break;
                case NetType.LightEnd: if (seat) OnEnd(m.seat); break;
            }
        }

        void OnLight(LightColor c, int at)
        {
            // máy này bị khựng, hoặc nạp màn lâu nên bắt đầu trễ: chạy theo lại đồng hồ của trọng tài
            if (_clock < at || _clock - at > 400) _clock = at;
            _s.Light = c; _s.LightAt = at;
            _ui.SetLight(c);
            Ctx.Sfx.Play(c == LightColor.Green ? _greenSound : c == LightColor.Yellow ? _yellowSound : _redSound, .7f);
            if (_opened || c != LightColor.Green) return;
            _opened = true;
            if (_held && _s.Racing(Me)) Run(true);   // giữ sẵn nút chờ đèn xanh đầu tiên thì chạy luôn
        }

        void OnEnd(int seat)
        {
            if (_over) return;
            _over = true; _running = false;
            _ui.Finish();
            for (int i = 0; i < _s.Count; i++) if (_s.Running(i)) _ui.Runners[i].SetRun((float)LightRules.PosAt(_s, i, Now), false);
            foreach (var v in _ui.Runners) v.SetLast(v.Index == seat);
            Tweener.Delay(500, () =>
            {
                _ui.Runners[seat].SetOut();
                _ui.Hint(seat == Me ? "Bạn bị loại!" : $"<color=#FFE14D>{Ctx.NameOf(seat)}</color> bị loại!");
                if (seat == Me) { _ui.SetWatching(true); Ctx.Sfx.Fail(); }
            }, _ui);
        }

        public override void Toast(string rich, float ms) => _ui.Toast(rich, ms);

        public override void SetVoices(Func<int, (string id, bool mic)> of)
        {
            foreach (var p in _ui.Runners) { var v = of(p.Index); p.SetVoice(v.id, v.mic); }
        }
    }
}
