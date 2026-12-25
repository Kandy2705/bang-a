using System;
using System.Collections.Generic;
using Game.Features.BombPass;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Peek
{
    /// <summary>
    /// Màn chơi Thò thụt (prefab MiniGames/Peek/Resources/MiniGames/PeekUI): quản trò ở giữa, mọi người ngồi thùng xung quanh.
    /// Chỉ lo phần hình. Luật và thứ tự sự việc nằm ở PeekGame.
    /// </summary>
    public class PeekUI : BaseUI
    {
        [Header("Sân")]
        [SerializeField] RectTransform _stage;
        [SerializeField] RectTransform _players;
        [SerializeField] PeekBarrelView _playerPrefab;
        [Header("Quản trò")]
        [SerializeField] PeekBarrelView _boss;
        [SerializeField] Sprite _bossIdle, _bossShout, _bossTrick, _bossLaugh;
        [SerializeField] RectTransform _bubble;
        [SerializeField] TMP_Text _bubbleText;
        [SerializeField] Color _outWord = new Color(.16f, .62f, .24f), _inWord = new Color(.88f, .22f, .16f);
        [Tooltip("Còn bao lâu để bấm")] [SerializeField] RectTransform _time;
        [SerializeField] Image _timeFill;
        [Header("Chữ và nút")]
        [SerializeField] TMP_Text _hintText;
        [SerializeField] CanvasGroup _hintGroup;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;
        [SerializeField] TMP_Text _roundText;
        [SerializeField] TMP_Text _roomText;
        [SerializeField] GameObject _watching;
        [SerializeField] PressArea _pauseButton;
        [Tooltip("Nút trên điện thoại")] [SerializeField] ThrowButtonView _outButton, _inButton;
        [Tooltip("Hai phím nhắc trên máy tính lúc mới vào")] [SerializeField] GameObject _keys;

        readonly List<PeekBarrelView> _views = new List<PeekBarrelView>();
        Vector2 _size;
        bool _touch, _laidTouch;
        Coroutine _toastAnim, _bubbleAnim;

        public event Action PauseRequested;
        public event Action<PeekAct> Pressed;
        public IReadOnlyList<PeekBarrelView> Players => _views;

        void Awake()
        {
            _pauseButton.Click += () => PauseRequested?.Invoke();
            _outButton.Pressed += () => Pressed?.Invoke(PeekAct.Out);
            _inButton.Pressed += () => Pressed?.Invoke(PeekAct.In);
        }

        /* ---------- dựng, xếp chỗ ---------- */
        public void Build(IList<(string name, CharacterData look)> players, int me, int lives)
        {
            for (int i = 0; i < players.Count; i++)
            {
                var v = Instantiate(_playerPrefab, _players);
                v.name = "Player " + i;
                v.Setup(i, players[i].name, players[i].look, i == me, lives);
                _views.Add(v);
            }
            _bubble.gameObject.SetActive(false); _time.gameObject.SetActive(false); _toast.gameObject.SetActive(false);
            _outButton.gameObject.SetActive(false); _inButton.gameObject.SetActive(false); _keys.SetActive(false);
            BossRest();
            SetWatching(false); Hint("");
            Canvas.ForceUpdateCanvases();
            Layout();
        }

        void Update() => Layout();

        void Layout()
        {
            var full = _stage.rect.size;
            if (_views.Count == 0 || full.x <= 0 || full == _size && _touch == _laidTouch) return;
            _size = full; _laidTouch = _touch;
            bool wide = full.x >= full.y;
            int n = _views.Count;
            float s = wide ? full.y * (n > 6 ? .23f : .26f) / PeekBarrelView.DesignHeight : full.x * (n > 6 ? .2f : .23f) / PeekBarrelView.DesignWidth;
            float up = s * PeekBarrelView.DesignHeight, below = s * PeekBarrelView.DesignBelow, half = s * PeekBarrelView.DesignWidth / 2;

            // đáy thùng của mọi người nằm trên một hình bầu dục, chừa chỗ cho đầu ở trên, tim và tên ở dưới
            float top = full.y / 2 - (wide ? 26 : 330) - up, bottom = -full.y / 2 + (wide ? 22 : _touch ? 520 : 150) + below;
            // người trên cùng ngồi chếch sang hai bên chứ không ở chính giữa, nên hình bầu dục cao hơn khung một chút
            float step = 2 * Mathf.PI / n, high = Mathf.Cos(step / 2), low = n % 2 == 0 ? high : 1;
            float ry = (top - bottom) / (high + low), cy = bottom + ry * low;
            float rx = wide ? Mathf.Min(full.y * .68f, full.x / 2 - half - (_touch ? 300 : 40)) : full.x / 2 - half - 24;
            for (int i = 0; i < n; i++)
            {
                float a = -Mathf.PI / 2 - (n % 2 == 0 ? step / 2 : 0) - step * i;
                _views[i].Rect.localScale = Vector3.one * s;
                _views[i].Rect.anchoredPosition = new Vector2(rx * Mathf.Cos(a), n == 2 ? (top + bottom) / 2 : cy + ry * Mathf.Sin(a));
            }
            // ai ngồi thấp hơn thì vẽ sau, nằm trên
            var order = new List<PeekBarrelView>(_views);
            order.Sort((a, b) => b.Rect.anchoredPosition.y.CompareTo(a.Rect.anchoredPosition.y));
            for (int i = 0; i < n; i++) order[i].transform.SetSiblingIndex(i);

            float bs = wide ? full.y * .4f / 562 : full.x * .34f / PeekBarrelView.DesignWidth;
            _boss.Rect.localScale = Vector3.one * bs;
            var at = _boss.Rect.anchoredPosition = new Vector2(0, (top + bottom) / 2 + (up - below) / 2 - 562 * bs / 2 - (n % 2 == 1 && wide ? -30 : wide ? 10 : full.y * .035f));
            // không ai ngồi ở chính giữa phía trên, nên bong bóng nằm trên đầu quản trò là không đè ai
            float bw = bs * (wide ? 1 : .75f);
            _bubble.anchoredPosition = at + new Vector2(0, 545 * bs);
            _bubble.sizeDelta = new Vector2(320, 200) * bw;
            _bubbleText.fontSize = 84 * bw;
        }

        /* ---------- quản trò ---------- */
        public void BossTo(PeekAct act, bool feint)
        {
            _boss.Body.sprite = feint ? _bossTrick : _bossShout;
            // nhứ thì chỉ nhích nửa chừng, làm thật mới thò hết hoặc thụt hết
            _boss.To(act == PeekAct.Out ? feint ? .72f : 1 : feint ? .26f : 0);
        }

        public void BossRest(bool laugh = false) { _boss.Body.sprite = laugh ? _bossLaugh : _bossIdle; _boss.Rest(); }

        public void Say(PeekAct word)
        {
            _bubbleText.text = word == PeekAct.Out ? "THÒ!" : "THỤT!";
            _bubbleText.color = word == PeekAct.Out ? _outWord : _inWord;
            _bubble.gameObject.SetActive(true);
            Tweener.Stop(_bubbleAnim);
            _bubbleAnim = Tweener.Run(900, k => _bubble.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .09f, .16f, .9f, 1 }, new[] { .3f, 1.15f, 1, 1, 0f }), () => _bubble.gameObject.SetActive(false), _bubble);
        }

        /// <summary>Thanh giờ dưới chân quản trò, 1 là đầy. Không trong lượt thì ẩn.</summary>
        public void ShowTime(float left)
        {
            bool on = left > 0;
            if (_time.gameObject.activeSelf != on) _time.gameObject.SetActive(on);
            if (!on) return;
            _timeFill.rectTransform.anchorMax = new Vector2(left, 1);
            _timeFill.color = Color.Lerp(_inWord, _outWord, left * 1.4f - .2f);
        }

        /// <summary>Hết màn: quản trò cười, cất nút.</summary>
        public void Finish(int seat)
        {
            ShowTime(0);
            _outButton.gameObject.SetActive(false); _inButton.gameObject.SetActive(false); _keys.SetActive(false);
            BossRest(true); _boss.To(1);
            foreach (var v in _views) if (v.Index != seat) v.Cheer();
        }

        /* ---------- chữ, nút ---------- */
        /// <param name="ready">Đang tới lượt bấm.</param>
        public void ShowControls(bool touch, bool buttons, bool keys, bool ready)
        {
            _touch = touch;
            foreach (var b in new[] { _outButton, _inButton })
            {
                if (b.gameObject.activeSelf != buttons) b.gameObject.SetActive(buttons);
                if (buttons && b.Ready != ready) b.SetReady(ready);
            }
            if (_keys.activeSelf != keys) _keys.SetActive(keys);
        }

        public void Hint(string rich)
        {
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
