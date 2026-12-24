using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.BombPass
{
    /// <summary>
    /// Màn chơi Bom chuyền tay (prefab MiniGames/BombPass/Resources/MiniGames/BombPassUI): sân, người ngồi quanh, quả bom, vụ nổ, chữ hướng dẫn.
    /// Chỉ lo phần hình. Luật và thứ tự sự việc nằm ở BombPassGame.
    /// Kéo SeatArea để đổi chỗ vòng người ngồi (màn ngang và màn dọc lưu riêng); chân mọi người nằm trên elip vừa khít khung đó.
    /// </summary>
    public class BombPassUI : BaseUI
    {
        [Header("Sân")]
        [SerializeField] RectTransform _stage;
        [SerializeField] RectTransform _seatArea;
        [SerializeField] RectTransform _players;
        [SerializeField] BombPlayerView _playerPrefab;
        [SerializeField] BombView _bomb;
        [Header("Vụ nổ")]
        [SerializeField] RectTransform _boom;
        [SerializeField] Image _explosion;
        [SerializeField] Image _boomText;
        [SerializeField] Image[] _smokes;
        [SerializeField] Image _flash;
        [Header("Chữ và nút")]
        [SerializeField] RectTransform _hint;
        [SerializeField] TMP_Text _hintText;
        [SerializeField] CanvasGroup _hintGroup;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;
        [Tooltip("\"Màn 2/5\", hoặc số người còn lại khi chơi thử")] [SerializeField] TMP_Text _roundText;
        [SerializeField] TMP_Text _roomText;
        [SerializeField] GameObject _watching;
        [SerializeField] PressArea _pauseButton;
        [Header("Nút chuyền bom trên điện thoại")]
        [SerializeField] ThrowButtonView _leftButton;
        [SerializeField] ThrowButtonView _rightButton;
        [Tooltip("Nút mở khiên")] [SerializeField] ThrowButtonView _shieldButton;

        readonly List<BombPlayerView> _views = new List<BombPlayerView>();
        Vector2 _size;
        Rect _area;
        float _s = 300;      // cỡ một nhân vật
        int _holder = -1;
        Coroutine _toastAnim;
        bool _urgent;        // bạn đang cầm bom: chữ hướng dẫn nhún liên tục

        public event Action<int> Picked;
        public event Action PauseRequested;
        /// <summary>Bấm nút chuyền sang trái (-1) hoặc phải (1).</summary>
        public event Action<int> SidePicked;
        public event Action ShieldPressed;
        public IReadOnlyList<BombPlayerView> Players => _views;
        public BombView Bomb => _bomb;

        void Awake()
        {
            _pauseButton.Click += () => PauseRequested?.Invoke();
            _leftButton.Pressed += () => SidePicked?.Invoke(-1);
            _rightButton.Pressed += () => SidePicked?.Invoke(1);
            _shieldButton.Pressed += () => ShieldPressed?.Invoke();
        }

        /* ---------- dựng, xếp chỗ ---------- */
        public void Build(IList<(string name, CharacterData look, bool me)> players)
        {
            foreach (var v in _views) if (v != null) Destroy(v.gameObject);
            _views.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                var v = Instantiate(_playerPrefab, _players);
                v.name = "Player " + i;
                v.Setup(i, players[i].name, players[i].look, players[i].me);
                v.Picked += seat => Picked?.Invoke(seat);
                _views.Add(v);
            }
            _holder = -1; _urgent = false;
            _bomb.Hide();
            _boom.gameObject.SetActive(false);
            _flash.color = new Color(1, 1, 1, 0);
            _toast.gameObject.SetActive(false);
            SetWatching(false); Hint("");
            _size = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            Layout();
        }

        void Update()
        {
            Layout();
            if (_holder >= 0) _bomb.StayAt(_views[_holder].BombPos);
            _hint.localScale = Vector3.one * (_urgent ? 1.04f + .04f * Mathf.Sin(Time.time * 9) : 1);
        }

        // tính theo cỡ nhân vật: đầu cộng quả bom giơ cao, và bảng tên dưới chân
        const float HeadRoom = 1.46f, FootRoom = .2f;

        void Layout()
        {
            var full = _players.rect.size;
            _seatArea.TryGetComponent<OrientationRect>(out var or);
            if (or != null) or.Refresh();
            var area = new Rect((Vector2)_seatArea.localPosition + _seatArea.rect.min, _seatArea.rect.size);
            if (_views.Count == 0 || full.x <= 0 || (full == _size && area == _area)) return;
            _size = full; _area = area;

            // ghế 0 ở giữa phía dưới, các ghế sau đi theo cùng chiều với Bằng Á, giống nhau trên mọi máy
            int n = _views.Count;
            float crowd = Mathf.Clamp01((n - 3) / 5f), rx = area.width / 2;
            _s = full.x >= full.y
                ? Mathf.Min(full.y * Mathf.Lerp(.248f, .232f, crowd), full.x * Mathf.Lerp(.18f, .145f, crowd))
                : Mathf.Min(full.x * Mathf.Lerp(.32f, .25f, crowd), full.y * .17f);
            float top = Mathf.Min(area.yMax, full.y / 2 - HeadRoom * _s), bottom = Mathf.Max(area.yMin, -full.y / 2 + FootRoom * _s);
            float cy = (top + bottom) / 2, ry = (top - bottom) / 2;
            rx = Mathf.Min(rx, full.x / 2 - _s * .52f);
            for (int i = 0; i < n; i++)
            {
                float a = (90 + i * 360f / n) * Mathf.Deg2Rad;
                _views[i].Rect.localPosition = new Vector3(area.center.x + Mathf.Cos(a) * rx, cy - Mathf.Sin(a) * ry);
                _views[i].Rect.localScale = Vector3.one * (_s / BombPlayerView.DesignSize);
            }
            foreach (var v in _views.OrderByDescending(v => v.Rect.localPosition.y)) v.transform.SetAsLastSibling();   // ngồi gần thì đè lên người ngồi xa
            _bomb.Rect.localScale = _boom.localScale = Vector3.one * (_s / BombPlayerView.DesignSize);
        }

        /* ---------- bom ---------- */
        /// <summary>Vòng mới: bom hiện ra ở giữa sân rồi rơi vào tay <paramref name="seat"/>.</summary>
        public void DropBomb(int seat, float ms)
        {
            Release();
            _bomb.Drop(_seatArea.localPosition + new Vector3(0, _s * .9f), () => _views[seat].BombPos, ms, _s * .5f);
        }

        /// <summary>Bom đã nằm trên tay người này, cầm được <paramref name="ms"/> rồi bom tự bay đi.</summary>
        public void Hold(int seat, float ms)
        {
            Release();
            _holder = seat;
            _bomb.StartHold(ms);
            _views[seat].Holding = true;
            _views[seat].Danger = _bomb.Stage == 2;
            _views[seat].Pop();
        }

        void Release()
        {
            _holder = -1;
            foreach (var v in _views) v.Holding = v.Danger = false;
        }

        /// <summary>Chỗ cao nhất trên đường bay từ độ cao a sang b với vòng cung cao h.</summary>
        static float Peak(float a, float b, float h)
        {
            float k = Mathf.Clamp01(.5f + (b - a) / (8 * h));
            return Mathf.Lerp(a, b, k) + h * 4 * k * (1 - k);
        }

        public void ThrowBomb(int from, int to, float ms, Action landed)
        {
            Release();
            _views[from].Pop();
            Vector2 a = _views[from].BombPos, b = _views[to].BombPos;
            // ném gần thì vòng cung thấp, và không bay vọt khỏi mép trên màn hình: phải thấy bom để canh giờ mở khiên
            float limit = _size.y / 2 - _s * .3f, h = Mathf.Max(_s * .2f, (b - a).magnitude * .22f), step = h / 12;
            while (h > step && Peak(a.y, b.y, h) > limit) h -= step;
            _bomb.Fly(a, () => _views[to].BombPos, ms, h, landed);
        }

        public void SetStage(int stage)
        {
            _bomb.SetStage(stage);
            if (_holder >= 0) _views[_holder].Danger = stage == 2;
        }

        /// <summary>Bom nổ trên tay người này: chớp trắng, khói, chữ BÙM!, rung sân, người đó choáng.</summary>
        public void Explode(int seat)
        {
            Vector2 at = _views[seat].BombPos;
            Release();
            _bomb.Hide();
            _boom.gameObject.SetActive(true);
            _boom.SetAsLastSibling();
            _boom.localPosition = at;
            float k0 = _s / BombPlayerView.DesignSize;

            // chữ BÙM! luôn nằm trọn trong màn hình dù người bị nổ ngồi sát mép
            var half = _boomText.rectTransform.rect.size * .6f * k0;
            Vector2 lim = _size / 2 - half, want = at + new Vector2(0, _s * .1f);
            var textAt = new Vector2(Mathf.Clamp(want.x, -lim.x, lim.x), Mathf.Clamp(want.y, -lim.y, lim.y)) - at;
            _boomText.rectTransform.anchoredPosition = textAt / k0;

            var dir = new Vector2[_smokes.Length];
            for (int i = 0; i < dir.Length; i++) { float a = (i + .3f) * Mathf.PI * 2 / dir.Length; dir[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .7f); }
            Tweener.Run(1900, k =>
            {
                float t = k * 1900;
                float e = Mathf.Clamp01(t / 620);
                _explosion.rectTransform.localScale = Vector3.one * Tweener.Keys(e, new[] { 0, .35f, 1 }, new[] { .15f, 1.1f, 1.3f });
                _explosion.rectTransform.localEulerAngles = new Vector3(0, 0, 20 * e);
                _explosion.color = new Color(1, 1, 1, e < .55f ? 1 : 1 - (e - .55f) / .45f);
                float w = Mathf.Clamp01((t - 80) / 1500);
                _boomText.rectTransform.localScale = Vector3.one * Tweener.Keys(w, new[] { 0, .12f, .2f, .85f, 1 }, new[] { 0, 1.25f, 1, 1.05f, .6f });
                _boomText.color = new Color(1, 1, 1, w < .85f ? 1 : (1 - w) / .15f);
                float m = Mathf.Clamp01((t - 180) / 1300);
                for (int i = 0; i < _smokes.Length; i++)
                {
                    var rt = _smokes[i].rectTransform;
                    rt.anchoredPosition = dir[i] * Mathf.Lerp(40, 230, Tweener.EaseOut(m)) + new Vector2(0, 60 * m);
                    rt.localScale = Vector3.one * Mathf.Lerp(.35f, 1, Tweener.EaseOut(m));
                    rt.localEulerAngles = new Vector3(0, 0, (i % 2 == 0 ? 40 : -40) * m);
                    _smokes[i].color = new Color(1, 1, 1, m <= 0 ? 0 : (1 - m) * .95f);
                }
            }, () => _boom.gameObject.SetActive(false), _boom);
            Tweener.Run(360, k => _flash.color = new Color(1, 1, .9f, .75f * (1 - k)), null, _flash);
            float sh = _s * .07f;
            Tweener.Run(520, k => _stage.anchoredPosition = k >= 1 ? Vector2.zero : new Vector2(Mathf.Sin(k * 60), Mathf.Cos(k * 47)) * sh * (1 - k), null, _stage);
            Tweener.Delay(140, () => _views[seat].SetOut(), _views[seat]);
        }

        /// <summary>Lượt bạn ném: ném được cho ai, ai đang bị khoá (-1 là không). Những người khác mờ đi. null là chưa tới lượt bạn.</summary>
        public void SetPickable(IList<int> seats, int blocked = -1)
        {
            foreach (var v in _views)
            {
                v.Pickable = seats != null && seats.Contains(v.Index);
                v.Blocked = seats != null && v.Index == blocked;
                v.Dim = seats != null && !v.Pickable && !v.Blocked && !v.IsMe;
            }
        }

        /* ---------- trái, phải ---------- */
        /// <summary>
        /// Trong hai người ngồi cạnh <paramref name="me"/>, ai ở bên trái trên màn hình. Hai người nằm trên dưới nhau
        /// (bạn ngồi ở mép bàn) thì lấy theo tay trái của bạn khi quay mặt vào giữa bàn.
        /// </summary>
        public (int left, int right) Sides(int me, IList<int> beside)
        {
            if (beside.Count == 0) return (-1, -1);
            if (beside.Count == 1) return (beside[0], beside[0]);
            Layout();
            Vector2 a = _views[beside[0]].Rect.localPosition, b = _views[beside[1]].Rect.localPosition;
            bool first = Mathf.Abs(a.x - b.x) > _s * .3f ? a.x < b.x
                : _views[me].Rect.localPosition.x < _area.center.x ? a.y > b.y : a.y < b.y;
            return first ? (beside[0], beside[1]) : (beside[1], beside[0]);
        }

        /// <summary>Ghi A / D (hoặc mũi tên) lên hai người ngồi cạnh. Chỉ còn một người thì không cần ghi.</summary>
        public void MarkSides(int left, int right, bool touch)
        {
            foreach (var v in _views) v.SetSide(left == right ? 0 : v.Index == left ? -1 : v.Index == right ? 1 : 0, touch);
        }

        public void ShowTouchButtons(bool on) { _leftButton.gameObject.SetActive(on); _rightButton.gameObject.SetActive(on); _shieldButton.gameObject.SetActive(on); }
        public void ReadySideButtons(bool left, bool right) { _leftButton.SetReady(left); _rightButton.SetReady(right); }

        /// <summary>Bom đang bay tới bạn: nút khiên phập phồng, máy tính thì hiện phím Space cạnh nhân vật.</summary>
        public void ReadyShield(int me, bool can, bool incoming, bool touch)
        {
            _shieldButton.SetReady(can);
            _shieldButton.Urgent = can && incoming;
            if (me >= 0) _views[me].ShowShieldKey(can && incoming && !touch, _views[me].Rect.localPosition.x > _area.center.x ? -1 : 1);
        }

        /* ---------- chữ ---------- */
        public void Hint(string rich, bool urgent = false)
        {
            _urgent = urgent;
            _hintGroup.alpha = string.IsNullOrEmpty(rich) ? 0 : 1;
            _hintText.text = rich ?? "";
        }

        public void Toast(string rich, float ms = 1600)
        {
            _toastText.text = rich;
            _toast.gameObject.SetActive(true);
            Tweener.Stop(_toastAnim);
            _toastAnim = Tweener.Run(ms, k => _toast.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .1f, .16f, .9f, 1 }, new[] { 0, 1.1f, 1, 1, 0f }), () => _toast.gameObject.SetActive(false), _toast);
        }

        public void SetRound(string text) => _roundText.text = text;
        public void SetRoom(string text) => _roomText.text = text ?? "";
        public void SetWatching(bool on) => _watching.SetActive(on);
    }
}
