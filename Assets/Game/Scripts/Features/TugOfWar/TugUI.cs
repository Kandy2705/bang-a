using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.BombPass;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.TugOfWar
{
    /// <summary>
    /// Màn chơi Kéo co (prefab MiniGames/TugOfWar/Resources/MiniGames/TugOfWarUI): sân, hai đội, dây, cờ, thanh nhịp.
    /// Chỉ lo phần hình. Luật và thứ tự sự việc nằm ở TugGame.
    /// </summary>
    public class TugUI : BaseUI
    {
        [Header("Sân")]
        [SerializeField] RectTransform _stage;
        [SerializeField] RectTransform _background;
        [Tooltip("Cả hai đội, dây và cờ: trượt sang trái phải theo dây")] [SerializeField] RectTransform _pull;
        [SerializeField] RectTransform _bodies;
        [SerializeField] RectTransform _hands;
        [SerializeField] TugPlayerView _playerPrefab;
        [SerializeField] RectTransform _rope;
        [SerializeField] RectTransform _flag;
        [Tooltip("Vạch thắng của đội trái, đội phải")] [SerializeField] RectTransform[] _lines;
        [Tooltip("Bụi sau lưng đội trái, đội phải")] [SerializeField] Image[] _dusts;
        [Tooltip("Chữ DÔ TA! trên đầu đội trái, đội phải")] [SerializeField] Image[] _cheers;
        [Header("Thanh nhịp")]
        [SerializeField] RectTransform _bar;
        [SerializeField] RectTransform _drum;
        [SerializeField] Image _drumImage;
        [SerializeField] Image _drumGlow;
        [SerializeField] RectTransform _notes;
        [SerializeField] Image _notePrefab;
        [Tooltip("Phím Space dưới trống, chỉ hiện trên máy tính lúc mới vào")] [SerializeField] RectTransform _key;
        [Tooltip("Nốt hiện ra trước nhịp chừng này (ms)")] [SerializeField] float _noteLeadMs = 1700;
        [SerializeField] Color _perfectColor = new Color(1, .87f, .25f), _goodColor = new Color(.5f, .95f, .55f), _missColor = new Color(.62f, .58f, .66f);
        [Header("Chữ và nút")]
        [SerializeField] TMP_Text _hintText;
        [SerializeField] CanvasGroup _hintGroup;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;
        [SerializeField] TMP_Text _roundText;
        [SerializeField] TMP_Text _roomText;
        [SerializeField] GameObject _watching;
        [SerializeField] PressArea _pauseButton;
        [Tooltip("Nút kéo trên điện thoại")] [SerializeField] ThrowButtonView _pullButton;

        readonly List<TugPlayerView> _views = new List<TugPlayerView>();
        readonly List<Image> _pool = new List<Image>();
        readonly Coroutine[] _cheerAnim = new Coroutine[2], _dustAnim = new Coroutine[2];
        Vector2 _size;
        float _s = 280, _travel = 110, _ropeY;
        float _ropeWant, _ropeAt;   // -1 là qua vạch đội trái, 1 là qua vạch đội phải
        float _beatPop, _hitPop, _shake;
        Color _hitColor;
        Coroutine _toastAnim;

        public event Action PauseRequested;
        public event Action PullPressed;
        public IReadOnlyList<TugPlayerView> Players => _views;

        void Awake()
        {
            _pauseButton.Click += () => PauseRequested?.Invoke();
            _pullButton.Pressed += () => PullPressed?.Invoke();
        }

        /* ---------- dựng, xếp chỗ ---------- */
        public void Build(IList<(string name, CharacterData look, TugPosesSO pose, int team, bool me)> players)
        {
            // người đầu tiên của mỗi đội đứng ngoài cùng, vẽ trước; người gần cờ vẽ sau nên nằm trên
            var spot = new int[2];
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                var v = Instantiate(_playerPrefab, _bodies);
                v.name = "Player " + i;
                v.Setup(i, p.name, p.look, p.pose, p.team, p.me, spot[p.team]++ % 2, _hands);
                _views.Add(v);
            }
            foreach (var i in _dusts.Concat(_cheers)) i.gameObject.SetActive(false);
            _notePrefab.gameObject.SetActive(false);
            _toast.gameObject.SetActive(false); _key.gameObject.SetActive(false); _pullButton.gameObject.SetActive(false);
            SetWatching(false); Hint("");
            Canvas.ForceUpdateCanvases();
            Layout();
        }

        void Update()
        {
            Layout();
            float dt = Time.deltaTime;
            _ropeAt = Mathf.Lerp(_ropeAt, _ropeWant, 1 - Mathf.Exp(-dt * 7));
            _pull.anchoredPosition = new Vector2(_ropeAt * _travel, _ropeY);
            _flag.localRotation = Quaternion.Euler(0, 0, 4 * Mathf.Sin(Time.time * 4) - (_ropeWant - _ropeAt) * 60);

            _beatPop = Mathf.MoveTowards(_beatPop, 0, dt * 5); _hitPop = Mathf.MoveTowards(_hitPop, 0, dt * 4); _shake = Mathf.MoveTowards(_shake, 0, dt * 4);
            _drum.localScale = Vector3.one * (1 + .08f * _beatPop + .14f * _hitPop);
            _drum.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 70) * 10 * _shake, 0);
            _drumImage.color = Color.Lerp(Color.white, _missColor, _shake);
            _drumGlow.color = new Color(_hitColor.r, _hitColor.g, _hitColor.b, _hitPop);
            if (_key.gameObject.activeSelf) _key.localScale = Vector3.one * (1 + .1f * _beatPop);
        }

        void Layout()
        {
            var full = ((RectTransform)_pull.parent).rect.size;
            if (_views.Count == 0 || full.x <= 0 || full == _size) return;
            _size = full;
            bool wide = full.x >= full.y;
            int k = Mathf.Max(1, _views.Count / 2);
            // tính theo cỡ nhân vật: người đầu cách cờ bao xa, người sau cách người trước bao xa, dây đi được bao xa
            float first = wide ? .68f : .6f, step = wide ? .6f : .46f, travel = wide ? .42f : .36f;
            _s = Mathf.Min(full.x / 2 / (first + travel + .74f + step * (k - 1)), wide ? full.y * .33f : full.x * .34f);
            _travel = travel * _s;
            _ropeY = -full.y / 2 + full.y * .385f;

            var spot = new int[2];
            foreach (var v in _views)
            {
                float x = (first + step * (k - 1 - spot[v.Team]++)) * _s;
                v.Rect.localPosition = new Vector3(v.Team == 0 ? -x : x, 0);
                v.Rect.localScale = Vector3.one * (_s / TugPlayerView.DesignSize);
            }

            float thick = .115f * _s / _rope.sizeDelta.y;
            _rope.localScale = Vector3.one * thick;
            // hai đầu dây thắt nút là con của dây, neo ở hai mép nên tự ló ra sau người cuối
            _rope.sizeDelta = new Vector2(2 * (first + step * (k - 1) + .54f) * _s / thick, _rope.sizeDelta.y);
            _flag.localScale = Vector3.one * (_s * .4f / _flag.sizeDelta.x);
            _flag.anchoredPosition = new Vector2(0, .04f * _s);

            // vạch thắng cùng hàng với vạch giữa vẽ sẵn trong hình nền
            float bgH = _background.rect.height, bottom = _background.localPosition.y - bgH * _background.pivot.y;
            for (int i = 0; i < 2; i++)
            {
                _lines[i].anchoredPosition = new Vector2((i == 0 ? -1 : 1) * _travel, bottom + bgH * .283f);
                _lines[i].sizeDelta = new Vector2(Mathf.Min(bgH * .014f, .07f * _s), bgH * .124f);
                float mid = (first + step * (k - 1) / 2f + .12f) * _s, back = (first + step * (k - 1) + .74f) * _s, side = i == 0 ? -1 : 1;
                _cheers[i].rectTransform.anchoredPosition = new Vector2(side * mid, _ropeY + (wide ? .98f : 1.15f) * _s);
                _cheers[i].rectTransform.sizeDelta = new Vector2(1.35f, 1.35f * 480 / 1024) * _s;
                _dusts[i].rectTransform.anchoredPosition = new Vector2(side * back, -.22f * _s);
                _dusts[i].rectTransform.sizeDelta = new Vector2(.8f, .4f) * _s;
            }
            _bar.sizeDelta = new Vector2(Mathf.Min(1040, full.x * .92f), _bar.sizeDelta.y);
        }

        /* ---------- nhịp ---------- */
        /// <summary>Đặt các nốt theo giờ của màn: hai bên cùng chạy vào, gặp nhau giữa trống đúng lúc phải bấm.</summary>
        /// <param name="pressed">Nhịp cuối bạn đã bấm: nốt của nó biến mất luôn.</param>
        public void ShowNotes(TugConfig cfg, float clock, int pressed)
        {
            int used = 0;
            float half = _bar.rect.width / 2 - 40;
            for (int b = Mathf.Max(0, pressed + 1); b < cfg.MaxBeats; b++)
            {
                float left = TugRules.BeatAt(cfg, b) - clock;
                if (left > _noteLeadMs) break;
                if (left < -cfg.GoodMs) continue;
                float x = Mathf.Max(0, left / _noteLeadMs) * half, alpha = left < 0 ? 1 + left / cfg.GoodMs : Mathf.Clamp01((_noteLeadMs - left) / 200);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (used == _pool.Count) _pool.Add(Instantiate(_notePrefab, _notes));
                    var n = _pool[used++];
                    n.gameObject.SetActive(true);
                    n.rectTransform.anchoredPosition = new Vector2(side * x, 0);
                    n.color = new Color(1, 1, 1, alpha);
                }
            }
            for (; used < _pool.Count; used++) _pool[used].gameObject.SetActive(false);
        }

        public void Beat() => _beatPop = 1;

        /// <summary>Bạn vừa bấm: trống loé vàng khi thật đúng, xanh khi gần đúng, xám và lắc khi trượt.</summary>
        public void ShowGrade(TugGrade g)
        {
            if (g == TugGrade.Miss) { _shake = 1; _hitPop = 0; return; }
            _hitColor = g == TugGrade.Perfect ? _perfectColor : _goodColor;
            _hitPop = g == TugGrade.Perfect ? 1 : .65f; _shake = 0;
        }

        public void SetRope(double rope) => _ropeWant = (float)rope;

        /// <summary>Cả đội cùng trúng nhịp: chữ DÔ TA! và bụi bay sau lưng.</summary>
        public void Cheer(int team)
        {
            Image text = _cheers[team], dust = _dusts[team];
            float side = team == 0 ? 1 : -1;
            text.gameObject.SetActive(true); dust.gameObject.SetActive(true);
            Tweener.Stop(_cheerAnim[team]); Tweener.Stop(_dustAnim[team]);
            _cheerAnim[team] = Tweener.Run(620, k =>
            {
                text.rectTransform.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .18f, .3f, .8f, 1 }, new[] { .3f, 1.12f, 1, 1, .8f });
                text.color = new Color(1, 1, 1, k < .8f ? 1 : (1 - k) / .2f);
            }, () => text.gameObject.SetActive(false), text);
            _dustAnim[team] = Tweener.Run(480, k =>
            {
                dust.rectTransform.localScale = new Vector3(side, 1, 1) * Mathf.Lerp(.5f, 1.1f, Tweener.EaseOut(k));
                dust.color = new Color(1, 1, 1, 1 - k);
            }, () => dust.gameObject.SetActive(false), dust);
        }

        /// <summary>Hết màn: dây về hẳn phía đội thắng, đội thắng ăn mừng.</summary>
        public void Finish(int team)
        {
            _ropeWant = team == 0 ? -1.15f : 1.15f;
            foreach (var n in _pool) n.gameObject.SetActive(false);
            _bar.gameObject.SetActive(false); _key.gameObject.SetActive(false); _pullButton.gameObject.SetActive(false);
            Cheer(team);
            foreach (var v in _views) if (v.Team == team) v.Cheer(4);
            float sh = _s * .05f;
            Tweener.Run(420, k => _stage.anchoredPosition = k >= 1 ? Vector2.zero : new Vector2(Mathf.Sin(k * 60), Mathf.Cos(k * 47)) * sh * (1 - k), null, _stage);
        }

        /* ---------- chữ, nút ---------- */
        public void ShowControls(bool button, bool key)
        {
            if (_pullButton.gameObject.activeSelf != button) _pullButton.gameObject.SetActive(button);
            if (button) _pullButton.SetReady(true);
            if (_key.gameObject.activeSelf != key) _key.gameObject.SetActive(key);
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
