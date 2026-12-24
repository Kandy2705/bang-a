using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Features.Gameplay.UI;
using Game.Features.Gameplay.Views;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Features.BangA
{
    /// <summary>
    /// Trò Bằng Á: nối luật (Core), sàn chơi (BoardView) và lớp giao diện trong ván (PlayUI).
    /// Trọng tài là server; phần nhận tin nằm ở BangAGame.Net.
    /// </summary>
    public partial class BangAGame : MiniGame
    {
        [SerializeField] BoardView _board;
        [SerializeField] PlayUI _playUI;
        [Header("Tiếng riêng của trò này, mỗi loại phát ngẫu nhiên một tiếng")]
        [SerializeField] AudioClip[] _bang;
        [SerializeField] AudioClip[] _aa;

        public enum EPhase { None, Intro, Aiming, Window, Result, Over }
        public EPhase Phase { get; private set; } = EPhase.None;
        public GameState State { get; private set; }
        public BoardView Board => _board;
        public override bool Playing => Phase != EPhase.None && Phase != EPhase.Over;

        int Me => Ctx.Me;

        static readonly System.Random Rnd = new System.Random();
        static double Rng() => Rnd.NextDouble();

        int _turnId;
        bool _firing, _gunPassing, _iPressed;
        float _clock, _bangAt, _aimStart;
        Func<int, (string id, bool mic)> _voiceOf;
        bool _tieTold;
        readonly List<(float at, Action fn)> _tasks = new List<(float, Action)>();

        void After(float ms, Action fn) => _tasks.Add((_clock + ms, fn));

        void Awake()
        {
            _board.Picked += Pick;
            _board.LayoutChanged += _ => UpdateHudLayout();
            _playUI.PauseRequested += AskPause;
            _playUI.PressA += Press;
            _playUI.PlayerRowClicked += ClickPlayer;
        }

        /// <summary>Hình cầm súng, chỉ của những nhân vật đang ngồi trong ván.</summary>
        public override IEnumerator Preload(MiniGameContext ctx)
        {
            var loads = ctx.Players.Select(p => p.Look).Where(l => l != null).Distinct()
                .Select(l => (look: l, load: Resources.LoadAsync<GunPosesSO>(GunPosesSO.PathOf(l)))).ToList();
            foreach (var l in loads) { yield return l.load; l.look.Guns = l.load.asset as GunPosesSO; }
        }

        protected override void OnBegin()
        {
            var st = Ctx.Settings;
            var players = Ctx.Players.Select((p, i) => new PlayerInfo(i.ToString(), p.Name)).ToList();
            State = Rules.CreateGame(players, new GameConfig { SpeedUp = st.speedUp, Penalty = !st.noPenalty }, () => 0);
            State.Shooter = Ctx.Begin.shooter;

            _board.Build(Ctx.Players.Select((p, i) => (p.Name, p.Look, i == Me)).ToList());
            _playUI.Show();
            _playUI.SetMode(Ctx.RoomText);
            _playUI.SetRound(Ctx.RoundText);
            _playUI.SetWatching(Ctx.Watching);
            _playUI.SetGoal(State.Cfg.WinScore, false);
            _playUI.Hint("");
            _playUI.SetPauseVisible(true);
            UpdateHudLayout();
            UpdateScoreboard();
            PlayIntro();   // server gửi "turn" khi màn chọn người bắn đầu chạy xong
        }

        /* ---------- vòng chơi ---------- */
        /// <summary>Bảng điểm bên trái: ảnh đầu, điểm của mọi người, người thấp nhất tô đỏ.</summary>
        void UpdateScoreboard()
        {
            _playUI.SetScores(Ctx.Players.Select((p, i) => (p.Look != null ? p.Look.Avatar : null, State.Scores[i], i == Me)).ToList());
            var low = Rules.Lowest(State.Scores);
            foreach (var p in _board.Players) p.SetLow(low.Count < State.Count && low.Contains(p.Index));
            ShowVoices();
        }

        /// <summary>Chọn người bắn đầu tiên: súng nhảy qua vài người rồi dừng ở State.Shooter.</summary>
        void PlayIntro()
        {
            Phase = EPhase.Intro;
            int n = State.Count, first = State.Shooter, hops = n + first + 1;
            _playUI.Hint("Chọn ngẫu nhiên người bắn đầu tiên…");
            for (int k = 0; k < hops; k++) { int kk = k; After(k * 110, () => { _board.GiveGun(kk % n, false); Ctx.Sfx.Tick(); }); }
            After(hops * 110 + 100, () =>
            {
                _board.GiveGun(first, true);
                _playUI.Toast(first == Me ? "<color=#1fa35a>Bạn</color> bắn trước!" : $"<b>{Ctx.NameOf(first)}</b> bắn trước!", 1300);
            });
        }

        void UpdateHudLayout()
        {
            if (!_playUI.IsOpen) return;
            bool touch = Application.isMobilePlatform || _board.Portrait;
            _playUI.SetLayout(touch, _board.S, _board.ToastAnchor);
        }

        /// <summary>Phần hình ảnh đầu lượt: đồng hồ 5 giây, gợi ý, cho phép chọn người nếu bạn cầm súng.</summary>
        int ShowAiming()
        {
            int tid = ++_turnId;
            Phase = EPhase.Aiming; _firing = false; _gunPassing = false; _aimStart = _clock;
            _board.Timer.Show(ETimerKind.Aim, State.Shooter == Me ? "Chọn người bắn" : $"{Ctx.NameOf(State.Shooter)} đang ngắm");
            if (State.Shooter == Me)
            {
                int blocked = Rules.BlockedTarget(State);
                _board.SetPickable(true, Me, blocked);
                string how = Application.isMobilePlatform ? "Chạm" : "Click";
                _playUI.Hint(blocked >= 0
                    ? $"<size=80%>Bạn và <b>{Ctx.NameOf(blocked)}</b> đã bắn qua lại {State.PairShots} lần liền\n<color=#FFE14D>{how}</color> vào người khác để bắn</size>"
                    : $"Bạn cầm súng! <color=#FFE14D>{how}</color> vào một người để bắn");
            }
            else
            {
                _board.SetPickable(false, -1);
                _playUI.Hint($"<color=#FFE14D>{Ctx.NameOf(State.Shooter)}</color> đang ngắm…");
            }
            return tid;
        }

        /// <summary>Phần hình ảnh lúc BANG: tiếng súng, mở đồng hồ cửa sổ Á.</summary>
        void ShowBang(int target)
        {
            Phase = EPhase.Window; _bangAt = _clock;
            Ctx.Sfx.Duck(true); // vặn nhỏ nhạc để nghe rõ tiếng Á
            Ctx.Sfx.PlayAny(_bang);
            _board.Bang(State.Shooter, target);
            _board.Timer.Show(ETimerKind.Aa, "Bấm Á!");
            _playUI.Hint($"Ai ngồi cạnh <color=#FFE14D>{Ctx.NameOf(target)}</color> thì bấm Á!");
        }

        static readonly Color Red = new Color(1f, .353f, .416f), Green = new Color(.357f, .878f, .541f);

        void ShowYell(int i, bool correct)
        {
            Ctx.Sfx.PlayAny(_aa, .9f);
            _board.Yell(i, correct);
            _board.Aura(i, !correct);
            if (!correct) _board.Float(i, State.Cfg.Penalty ? "−1" : "Sai!", Red, .55f, .75f, .45f);
        }

        /// <summary>Hiện kết quả lượt (ai sai, điểm), rồi chuyền súng và đợi server báo lượt sau.</summary>
        void ShowTurnResult(TurnResult res)
        {
            int tid = _turnId;
            Phase = EPhase.Result;
            Ctx.Sfx.Duck(false);
            _board.Timer.Set(0, 0); _board.Timer.Label("Hết giờ!"); _board.Timer.Shake();
            _playUI.Hint("");
            bool anyLate = false;
            foreach (var w in res.Wrong)
            {
                if (w.Reason != WrongReason.Late) continue;
                anyLate = true;
                _board.Aura(w.Player, true);
                _board.FloatLate(w.Player, Red, State.Cfg.Penalty);
            }
            if (!res.Nobody) Ctx.Sfx.Fail();
            foreach (var w in res.Wrong) _board.SetScore(w.Player, res.After[w.Player]);

            float t = anyLate ? 550 : 350;
            After(t, () => { if (tid == _turnId) _board.Timer.Hide(); });
            for (int k = 0; k < res.ShooterGain; k++)
            {
                int kk = k;
                After(t + k * 260, () =>
                {
                    if (tid != _turnId) return;
                    Ctx.Sfx.Ding();
                    _board.Float(res.Shooter, "+1", Green, .55f, (kk - (res.ShooterGain - 1) / 2f) * .45f);
                    _board.SetScore(res.Shooter, Mathf.Min(res.Before[res.Shooter] + kk + 1, res.After[res.Shooter]));
                });
            }
            // người bấm Á đúng: +1
            foreach (int c in res.Correct)
            {
                if (!State.Cfg.CorrectBonus) break;
                if (c == res.Shooter) continue;   // người bắn không được +1 Á
                int cc = c;
                After(t, () =>
                {
                    if (tid != _turnId) return;
                    _board.Float(cc, "+1", Green, .55f, cc == res.Shooter ? .6f : 0);
                    if (cc != res.Shooter) _board.SetScore(cc, res.After[cc]);
                });
            }
            if (State.Cfg.CorrectBonus && res.Correct.Exists(c => c != res.Shooter)) After(t, () => { if (tid == _turnId && res.ShooterGain == 0) Ctx.Sfx.Ding(); });
            t += res.ShooterGain * 260 + 250;
            After(t, () => { if (tid == _turnId) for (int i = 0; i < State.Count; i++) _board.SetScore(i, res.After[i], false); });
            After(t, () => { if (tid == _turnId) { UpdateScoreboard(); ShowRoundState(res); } });
            After(t + 800, () =>   // đủ để đọc +1 / −1; đổi số này thì đổi cả NetConst.ResultMs
            {
                if (tid != _turnId) return;
                if (State.Phase == Gameplay.Core.Phase.Over) { Phase = EPhase.Over; return; }   // server sẽ báo kết quả màn
                _board.AurasOff();
                _gunPassing = true;
                _board.PassGun(res.Shooter, res.Target, null);
            });
        }

        /// <summary>Có người đủ điểm: nói rõ ai bị loại, hoặc đang hoà nên còn chơi tiếp.</summary>
        void ShowRoundState(TurnResult res)
        {
            if (res.Loser >= 0)
            {
                _board.Aura(res.Loser, true);
                Ctx.Sfx.Fail();
                _playUI.Hint(res.Loser == Me ? "<color=#FF8A7A>Bạn thấp điểm nhất, bị loại!</color>" : $"<color=#FFE14D>{Ctx.NameOf(res.Loser)}</color> thấp điểm nhất, bị loại!");
                return;
            }
            _playUI.SetGoal(State.Cfg.WinScore, res.Tie);
            if (!res.Tie || _tieTold) return;
            _tieTold = true;
            _playUI.Toast("<color=#FFD23F>Hoà điểm thấp nhất!</color>\nChơi tiếp tới khi chỉ còn 1 người thấp nhất", 2600);
        }

        /* ---------- dùng chung với khung mini game ---------- */
        public override void Toast(string rich, float ms) => _playUI.Toast(rich, ms);

        public override void SetVoices(Func<int, (string id, bool mic)> of) { _voiceOf = of; ShowVoices(); }

        void ShowVoices()
        {
            if (_voiceOf == null) return;
            foreach (var p in _board.Players) { var v = _voiceOf(p.Index); p.SetVoice(v.id, v.mic); }
            _playUI.SetVoices(_voiceOf);
        }

        /* ---------- phím, đồng hồ ---------- */
        static bool SpacePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        void Update()
        {
            if (State == null || Paused) return;
            if (Playing && SpacePressed()) { _playUI.PressFeedback(); Press(); }

            _clock += Time.deltaTime * 1000f;
            for (int guard = 0; guard < 100; guard++)
            {
                int best = -1;
                for (int i = 0; i < _tasks.Count; i++) if (_tasks[i].at <= _clock && (best < 0 || _tasks[i].at < _tasks[best].at)) best = i;
                if (best < 0) break;
                var fn = _tasks[best].fn; _tasks.RemoveAt(best);
                fn();
            }
            if (Phase == EPhase.Aiming && State.Shooter == Me && !_firing) _board.AimAtPointer();
            if (Phase == EPhase.Aiming) { float left = State.Cfg.AimMs - (_clock - _aimStart); _board.Timer.Set(left / State.Cfg.AimMs, left); }
            else if (Phase == EPhase.Window) { float left = State.WindowMs - (_clock - _bangAt); _board.Timer.Set(left / State.WindowMs, left); }
        }
    }
}
