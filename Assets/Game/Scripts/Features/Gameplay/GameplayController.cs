using System;
using System.Collections.Generic;
using Game.Features.Gameplay.Core;
using Game.Features.Gameplay.Data;
using Game.Features.Gameplay.UI;
using Game.Features.Gameplay.Views;
using Game.Features.Online.Voice;
using Game.Foundation.Audio;
using Game.Foundation.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Features.Gameplay
{
    /// <summary>
    /// Điều khiển ván chơi online: nối luật (Core), sàn chơi (BoardView) và các màn hình UI.
    /// Phần nhận tin từ server nằm ở GameplayController.Online.
    /// </summary>
    public partial class GameplayController : MonoBehaviour
    {
        public const int Me = 0; // bạn luôn ngồi ghế 0 (giữa dưới)

        [SerializeField] BoardView _board;

        UIManager _ui;
        SfxService _sfx;
        GameplayConfigSO _config;
        GameSettings _settings;
        PlayUI _playUI;

        public enum EPhase { None, Intro, Aiming, Window, Result, Over }
        public EPhase Phase { get; private set; } = EPhase.None;
        public GameState State { get; private set; }

        static readonly System.Random Rnd = new System.Random();
        static double Rng() => Rnd.NextDouble();

        List<CharacterData> _cast = new List<CharacterData>();
        int _turnId;
        bool _firing, _gunPassing, _paused;
        float _clock, _bangAt, _aimStart;
        DateTime _started;
        readonly List<(float at, Action fn)> _tasks = new List<(float, Action)>();

        void After(float ms, Action fn) => _tasks.Add((_clock + ms, fn));

        public void Construct(UIManager ui, SfxService sfx, GameplayConfigSO config, GameSettings settings)
        {
            _ui = ui; _sfx = sfx; _config = config; _settings = settings;
            _board.Picked += i =>
            {
                if (_paused || Phase != EPhase.Aiming || State.Shooter != Me || _firing) return;
                if (i == Rules.BlockedTarget(State)) { _board.Float(i, "Đổi người!", Color.white, .17f); return; }   // lý do đang hiện ở dòng gợi ý
                OnlinePick(i);
            };
            _board.LayoutChanged += _ => UpdateHudLayout();
            _board.gameObject.SetActive(false);
            BindVoice();
        }

        /* ---------- vòng chơi ---------- */
        string NameOf(int i) => i == Me ? "Bạn" : State.Players[i].Name;
        static string Esc(string s) => s.Replace("<", "‹").Replace(">", "›");

        /// <summary>Dựng sàn và giao diện trong ván.</summary>
        void BuildTable(List<(string, CharacterData, bool)> looks, string mode)
        {
            _sfx.PlayMusic(); _sfx.Duck(false);
            _started = DateTime.Now;
            _board.gameObject.SetActive(true);
            _board.Build(looks);

            _playUI = _ui.ShowView<PlayUI>(EAssetUI.PlayUI);
            _playUI.PauseRequested -= TogglePause; _playUI.PauseRequested += TogglePause;
            _playUI.PressA -= OnTouchPressA; _playUI.PressA += OnTouchPressA;
            _playUI.PlayerRowClicked -= OnPlayerRow; _playUI.PlayerRowClicked += OnPlayerRow;
            _playUI.SetMode(mode);
            _playUI.Hint("");
            _playUI.SetPauseVisible(true);
            UpdateHudLayout();
            UpdateScoreboard();
        }

        /// <summary>Bảng điểm bên trái: ảnh đầu, tên, điểm của mọi người.</summary>
        void UpdateScoreboard()
        {
            if (_playUI == null || State == null) return;
            var list = new List<(string, Sprite, int, bool)>();
            for (int i = 0; i < State.Count; i++)
            {
                var look = i < _cast.Count ? _cast[i] : null;
                list.Add((State.Players[i].Name, look != null ? (look.Avatar != null ? look.Avatar : look.Normal) : null, State.Scores[i], i == Me));
            }
            _playUI.SetScores(list);
            RefreshVoiceBadges();
        }

        /// <summary>Chọn người bắn đầu tiên: súng nhảy qua vài người rồi dừng ở State.Shooter.</summary>
        void PlayIntro(Action then)
        {
            Phase = EPhase.Intro;
            int n = State.Count, first = State.Shooter, hops = n + first + 1;
            _playUI.Hint("Chọn ngẫu nhiên người bắn đầu tiên…");
            for (int k = 0; k < hops; k++) { int kk = k; After(k * 110, () => { _board.GiveGun(kk % n, false); _sfx.Tick(); }); }
            After(hops * 110 + 100, () =>
            {
                _board.GiveGun(first, true);
                _playUI.Toast(first == Me ? "<color=#1fa35a>Bạn</color> bắn trước!" : $"<b>{Esc(NameOf(first))}</b> bắn trước!", 1300);
            });
            if (then != null) After(hops * 110 + 1400, then);
        }

        void UpdateHudLayout()
        {
            if (_playUI == null || !_playUI.IsOpen) return;
            bool touch = Application.isMobilePlatform || _board.Portrait;
            _playUI.SetLayout(touch, _board.S, _board.ToastAnchor);
        }

        /// <summary>Phần hình ảnh đầu lượt: đồng hồ 5 giây, gợi ý, cho phép chọn người nếu bạn cầm súng.</summary>
        int ShowAiming()
        {
            int tid = ++_turnId;
            Phase = EPhase.Aiming; _firing = false; _gunPassing = false; _aimStart = _clock;
            _board.Timer.Show(ETimerKind.Aim, State.Shooter == Me ? "Chọn người bắn" : $"{NameOf(State.Shooter)} đang ngắm");
            if (State.Shooter == Me)
            {
                int blocked = Rules.BlockedTarget(State);
                _board.SetPickable(true, Me, blocked);
                string how = Application.isMobilePlatform ? "Chạm" : "Click";
                _playUI.Hint(blocked >= 0
                    ? $"<size=80%>Bạn và <b>{Esc(NameOf(blocked))}</b> đã bắn qua lại {State.PairShots} lần liền\n<color=#FFE14D>{how}</color> vào người khác để bắn</size>"
                    : $"Bạn cầm súng! <color=#FFE14D>{how}</color> vào một người để bắn");
            }
            else
            {
                _board.SetPickable(false, -1);
                _playUI.Hint($"<color=#FFE14D>{Esc(NameOf(State.Shooter))}</color> đang ngắm…");
            }
            return tid;
        }

        /// <summary>Phần hình ảnh lúc BANG: tiếng súng, mở đồng hồ cửa sổ Á.</summary>
        void ShowBang(int target)
        {
            Phase = EPhase.Window; _bangAt = _clock;
            _sfx.Duck(true); // vặn nhỏ nhạc để nghe rõ tiếng Á
            _sfx.Bang();
            _board.Bang(State.Shooter, target);
            _board.Timer.Show(ETimerKind.Aa, "Bấm Á!");
            _playUI.Hint($"Ai ngồi cạnh <color=#FFE14D>{Esc(NameOf(target))}</color> thì bấm Á!");
        }

        void OnTouchPressA() { if (!_paused && Phase != EPhase.Over) PressMe(); }

        void PressMe() => OnlinePressMe();

        static readonly Color Red = new Color(1f, .353f, .416f), Green = new Color(.357f, .878f, .541f);
        static readonly Dictionary<WrongReason, string> Reason = new Dictionary<WrongReason, string>
        {
            { WrongReason.TargetPressed, "lỡ kêu Á!" }, { WrongReason.Late, "không kịp!" }, { WrongReason.WrongPress, "bấm nhầm!" },
        };

        /// <summary>Hiện kết quả lượt (ai sai, điểm), rồi chuyền súng và đợi server báo lượt sau.</summary>
        void ShowTurnResult(TurnResult res)
        {
            int tid = _turnId;
            Phase = EPhase.Result;
            _sfx.Duck(false);
            _board.Timer.Set(0, 0); _board.Timer.Label("Hết giờ!"); _board.Timer.Shake();
            _playUI.Hint("");
            bool anyLate = false;
            foreach (var w in res.Wrong)
            {
                if (w.Reason != WrongReason.Late) continue;
                anyLate = true;
                _board.Aura(w.Player, true);
                if (State.Cfg.Penalty) _board.Float(w.Player, "−1", Red, .55f);
                _board.Float(w.Player, "Chậm!", Color.white, .28f, 0, State.Cfg.Penalty ? -.55f : 0);
            }
            if (!res.Nobody) _sfx.Fail();
            foreach (var w in res.Wrong) _board.SetScore(w.Player, res.After[w.Player]);

            float t = anyLate ? 550 : 350;
            After(t, () => { if (tid == _turnId) _board.Timer.Hide(); });
            for (int k = 0; k < res.ShooterGain; k++)
            {
                int kk = k;
                After(t + k * 260, () =>
                {
                    if (tid != _turnId) return;
                    _sfx.Ding();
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
            if (State.Cfg.CorrectBonus && res.Correct.Exists(c => c != res.Shooter)) After(t, () => { if (tid == _turnId && res.ShooterGain == 0) _sfx.Ding(); });
            t += res.ShooterGain * 260 + 250;
            After(t, () => { if (tid == _turnId) for (int i = 0; i < State.Count; i++) _board.SetScore(i, res.After[i], false); });
            After(t, () => { if (tid == _turnId) { UpdateScoreboard(); ShowTurnPopup(res); } });
            After(t + 1500, () =>
            {
                if (tid != _turnId) return;
                if (State.Phase == Core.Phase.Over) { ShowResult(); return; }
                _board.AurasOff();
                _gunPassing = true;
                _board.PassGun(res.Shooter, res.Target, null);
            });
        }

        /// <summary>Popup "Kết quả lượt này": cột cho người bắn (+N) và từng người dính (−1 hoặc lý do), tự tắt sau 1.5 giây.</summary>
        void ShowTurnPopup(TurnResult res)
        {
            string Who(int i) => i == Me ? "Bạn" : NameOf(i);
            Sprite Pose(int i, bool gun) { var c = _cast[i]; return gun && c.Gun != null ? c.Gun : c.Normal; }
            var cols = new List<(Sprite, string, int, string)>();
            if (!res.Nobody || res.Correct.Count > 0)
            {
                if (res.ShooterGain > 0 || res.ShooterWrong)
                    cols.Add((Pose(res.Shooter, true), Who(res.Shooter), res.After[res.Shooter] - res.Before[res.Shooter], "Không điểm"));
                foreach (var w in res.Wrong)
                {
                    if (w.Player == res.Shooter) continue;
                    cols.Add((Pose(w.Player, false), Who(w.Player), res.After[w.Player] - res.Before[w.Player], Reason[w.Reason]));
                }
                foreach (int c in res.Correct)
                    if (c != res.Shooter) cols.Add((Pose(c, false), Who(c), res.After[c] - res.Before[c], "Á đúng!"));
            }
            _playUI.ShowTurnResult(cols, Pose(res.Shooter, false), 1500);
        }

        string Summary(TurnResult res)
        {
            string Who(int i) => i == Me ? "Bạn" : Esc(NameOf(i));
            if (res.Nobody) return "<color=#1fa35a>Không ai dính!</color>";
            var parts = new List<string>();
            foreach (var w in res.Wrong) parts.Add($"<color=#e23b4c>{Who(w.Player)} {Reason[w.Reason]}</color>");
            string tail = res.ShooterWrong
                ? $"<color=#e23b4c>{Who(res.Shooter)} sai nên không được điểm</color>"
                : (res.ShooterGain > 0 ? $"<color=#1fa35a>{Who(res.Shooter)} +{res.ShooterGain}</color>" : "");
            string line = string.Join(" · ", parts);
            return tail.Length > 0 ? line + "\n" + tail : line;
        }

        void ShowResult()
        {
            Phase = EPhase.Over;
            int w = State.Winner;
            _board.AurasOff(); _playUI.Hint(""); _board.Timer.Hide();
            _sfx.Duck(true); _sfx.Win();
            var ranking = new List<(string, Sprite, int)>();
            foreach (int p in Rules.Ranking(State))
                ranking.Add((State.Players[p].Name + (p == Me && State.Players[p].Name != "Bạn" ? " <alpha=#88>(bạn)" : ""), _cast[p].Avatar != null ? _cast[p].Avatar : _cast[p].Normal, State.Scores[p]));
            var result = _ui.ShowView<ResultUI>(EAssetUI.ResultUI);
            result.Bind(w == Me ? "Bạn đã thắng!" : $"{Esc(State.Players[w].Name)} đã thắng!",
                _cast[w], ranking, $"Chạm {State.Cfg.WinScore} điểm trước!");
            result.AgainRequested -= OnlineAgain; result.AgainRequested += OnlineAgain;
            result.MenuRequested -= ShowOnline; result.MenuRequested += ShowOnline;
            var colors = new Color[_cast.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = _cast[i].Shirt;
            result.Confetti(colors);
        }

        /* ---------- menu, phím ---------- */
        public void TogglePause()
        {
            if (State == null || Phase == EPhase.Over || Phase == EPhase.None) return;
            RequestPause(!_paused);
        }

        void Resume() => RequestPause(false);

        const int KeySpace = 1, KeyPause = 2;

        static bool Key(int k)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            return k == KeySpace ? kb.spaceKey.wasPressedThisFrame : kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
#else
            return k == KeySpace ? Input.GetKeyDown(KeyCode.Space) : Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        void Update()
        {
            _net?.Pump();
            SfxService.VoiceActive = VoiceChat.OthersSpeaking;
            if (Phase != EPhase.None)
            {
                if (Key(KeySpace) && !_paused && Phase != EPhase.Over) { _playUI.PressFeedback(); PressMe(); }
                if (Key(KeyPause)) TogglePause();
            }

            if (State == null || _paused) return;
            _clock += Time.deltaTime * 1000f;
            for (int guard = 0; guard < 100; guard++)
            {
                int best = -1;
                for (int i = 0; i < _tasks.Count; i++) if (_tasks[i].at <= _clock && (best < 0 || _tasks[i].at < _tasks[best].at)) best = i;
                if (best < 0) break;
                var fn = _tasks[best].fn; _tasks.RemoveAt(best);
                fn();
            }
            if (State == null) return;
            if (Phase == EPhase.Aiming) { float left = State.Cfg.AimMs - (_clock - _aimStart); _board.Timer.Set(left / State.Cfg.AimMs, left); }
            else if (Phase == EPhase.Window) { float left = State.WindowMs - (_clock - _bangAt); _board.Timer.Set(left / State.WindowMs, left); }
        }
    }
}
