using System;
using System.Linq;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Foundation.Tween;
using UnityEngine;

namespace Game.Features.Peek
{
    /// <summary>
    /// Một màn Thò thụt trên máy này. Mỗi lượt trọng tài gửi trọn kế hoạch của quản trò (nhứ, làm thật, hô gì, hô lúc nào),
    /// máy này tự diễn và tự đo bạn bấm lúc nào tính từ lúc lượt hiện ra, nên mạng chậm không bị thiệt. Đúng sai thì chờ trọng tài chốt.
    /// Trọng tài là server, hoặc PeekDemo khi chơi thử. Gắn ở gốc prefab PeekUI, sống đúng một màn.
    /// </summary>
    [RequireComponent(typeof(PeekUI))]
    public class PeekGame : MiniGame
    {
        [Header("Tiếng quản trò. Muốn đổi giọng thì ghi đè file cùng tên, hoặc thêm nhiều file để đổi qua lại")]
        [SerializeField] AudioClip[] _outVoices;
        [SerializeField] AudioClip[] _inVoices, _laughs;
        [Header("Tiếng riêng của trò này")]
        [SerializeField] AudioClip _popSound;
        [SerializeField] AudioClip _duckSound, _missSound;

        PeekUI _ui;
        PeekCue _cue;            // lượt đang mở, null là đang nghỉ
        double _clock;           // ms từ lúc lượt này hiện ra
        bool _pressed, _said, _acted, _over;
        int[] _lives = new int[0];
        int _presses;            // bạn đã bấm mấy lần, để biết lúc nào thôi nhắc phím

        public PeekUI UI => _ui;
        public PeekCue Cue => _cue;
        public double Clock => _clock;
        public int[] Lives => _lives;
        public override bool Playing => !_over;

        protected override void OnBegin()
        {
            int n = Ctx.Players.Count;
            _lives = Enumerable.Repeat(new PeekConfig().Lives, n).ToArray();
            _ui = GetComponent<PeekUI>();
            _ui.PauseRequested += AskPause;
            _ui.Pressed += Press;
            _ui.Show();
            _ui.Build(Ctx.Players.Select(p => (p.Name, p.Look)).ToList(), Ctx.Me, _lives[0]);
            _ui.SetRoom(Ctx.RoomText);
            _ui.SetRound(Ctx.RoundText.Length > 0 ? Ctx.RoundText : $"{n} người");
            _ui.SetWatching(Ctx.Watching);
        }

        bool Open => _cue != null && !_over && _clock <= _cue.EndMs;

        void Update()
        {
            if (_ui == null || _over) return;
            bool playing = !Ctx.Watching;
            _ui.ShowControls(Controls.Touch, playing && Controls.Touch, playing && !Controls.Touch && _presses < 4, Open && !_pressed);
            if (Paused || _cue == null) return;
            _clock += Time.unscaledDeltaTime * 1000;

            if (!_said && _cue.Say != PeekAct.None && _clock >= _cue.FeintMs + _cue.SayMs)
            {
                _said = true;
                _ui.Say(_cue.Say);
                Ctx.Sfx.PlayAny(_cue.Say == PeekAct.Out ? _outVoices : _inVoices);
            }
            if (!_acted && _clock >= _cue.FeintMs) { _acted = true; _ui.BossTo(_cue.Act, false); }
            _ui.ShowTime(_acted ? 1 - (float)(_clock - _cue.FeintMs) / _cue.WindowMs : 0);
            if (Controls.UpPressed) Press(PeekAct.Out); else if (Controls.DownPressed) Press(PeekAct.In);
        }

        void Press(PeekAct act)
        {
            if (Paused || Ctx.Watching || _pressed || !Open) return;
            _pressed = true; _presses++;
            Ctx.Send(new NetMsg(NetType.PeekPress) { turn = _cue.Index, stage = (int)act, ms = (int)_clock });
            Show(Ctx.Me, act);
        }

        void Show(int seat, PeekAct act)
        {
            _ui.Players[seat].To(act == PeekAct.Out ? 1 : 0);
            Ctx.Sfx.Play(act == PeekAct.Out ? _popSound : _duckSound, seat == Ctx.Me ? .7f : .15f);
        }

        public override void OnMessage(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.PeekCue: OnCue(m); break;
                case NetType.PeekPress:
                    if (m.seat >= 0 && m.seat < _lives.Length && m.seat != Ctx.Me && _cue != null && _cue.Index == m.turn) Show(m.seat, (PeekAct)m.stage);
                    break;
                case NetType.PeekClose: OnClose(m); break;
                case NetType.PeekEnd: if (m.seat >= 0 && m.seat < _lives.Length) OnEnd(m.seat); break;
            }
        }

        void OnCue(NetMsg m)
        {
            _cue = new PeekCue { Index = m.turn, Act = (PeekAct)m.stage, Feint = (PeekAct)Math.Max(0, m.target), FeintMs = Math.Max(0, m.left), Say = (PeekAct)Math.Max(0, m.shooter), SayMs = m.ms, WindowMs = Math.Max(1, m.windowMs) };
            _clock = 0; _pressed = _said = _acted = false;
            foreach (var p in _ui.Players) p.Rest();
            if (_cue.Feint != PeekAct.None) _ui.BossTo(_cue.Feint, true);
        }

        void OnClose(NetMsg m)
        {
            bool anyone = false, me = false;
            for (int i = 0; i < _lives.Length && i < m.scores.Length; i++)
            {
                if (m.scores[i] < _lives[i]) { anyone = true; me |= i == Ctx.Me; }
                _lives[i] = m.scores[i];
                _ui.Players[i].SetLives(_lives[i]);
                _ui.Players[i].Rest();
            }
            _cue = null;
            _ui.ShowTime(0);
            _ui.BossRest(anyone);
            if (anyone) Ctx.Sfx.Play(_missSound, me ? .9f : .3f);
            if (me) Ctx.Sfx.PlayAny(_laughs, .7f);
        }

        void OnEnd(int seat)
        {
            if (_over) return;
            _over = true; _cue = null;
            _ui.Finish(seat);
            Ctx.Sfx.PlayAny(_laughs, .8f);
            Tweener.Delay(500, () =>
            {
                _ui.Players[seat].SetOut();
                _ui.Hint(seat == Ctx.Me ? "Bạn bị loại!" : $"<color=#FFE14D>{Ctx.NameOf(seat)}</color> bị loại!");
                if (seat == Ctx.Me) { _ui.SetWatching(true); Ctx.Sfx.Fail(); }
            }, _ui);
        }

        public override void Toast(string rich, float ms) => _ui.Toast(rich, ms);

        public override void SetVoices(Func<int, (string id, bool mic)> of)
        {
            foreach (var p in _ui.Players) { var v = of(p.Index); p.SetVoice(v.id, v.mic); }
        }
    }
}
