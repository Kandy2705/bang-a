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

namespace Game.Features.LightRace
{
    /// <summary>
    /// Màn chơi Đèn xanh đèn đỏ (prefab MiniGames/LightRace/Resources/MiniGames/LightRaceUI): đường đua, người nhảy, hộp đèn.
    /// Chỉ lo phần hình. Luật và thứ tự sự việc nằm ở LightGame.
    /// </summary>
    public class LightUI : BaseUI
    {
        [Header("Đường đua")]
        [SerializeField] RectTransform _stage;
        [SerializeField] RectTransform _background;
        [Tooltip("Đất bắt đầu ở đâu trong hình nền, tính từ dưới lên")] [SerializeField] float _groundTop = .665f;
        [Tooltip("Vạch mờ giữa hai làn")] [SerializeField] Image _laneLine;
        [Tooltip("Dải sáng ở làn của bạn")] [SerializeField] RectTransform _myLane;
        [SerializeField] RectTransform _start;
        [SerializeField] RectTransform _finish;
        [SerializeField] RectTransform _runners;
        [SerializeField] RectTransform _tags;
        [SerializeField] LightRunnerView _runnerPrefab;
        [Header("Đèn")]
        [SerializeField] RectTransform _box;
        [Tooltip("Bóng sáng: đỏ, xanh, vàng (thứ tự của LightColor)")] [SerializeField] Image[] _lamps;
        [Tooltip("Nhuộm màu cả sân theo đèn, để đang nhìn nhân vật vẫn biết đèn đổi")] [SerializeField] Image _tint;
        [SerializeField] Color[] _tints = { new Color(.9f, .08f, .1f, .2f), new Color(.2f, .9f, .3f, 0), new Color(1, .75f, .1f, .13f) };
        [Tooltip("Phím Space, chỉ hiện trên máy tính lúc mới vào")] [SerializeField] RectTransform _key;
        [Tooltip("Mười giây cuối")] [SerializeField] TMP_Text _time;
        [Header("Chữ và nút")]
        [SerializeField] TMP_Text _hintText;
        [SerializeField] CanvasGroup _hintGroup;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;
        [SerializeField] TMP_Text _roundText;
        [SerializeField] TMP_Text _roomText;
        [SerializeField] GameObject _watching;
        [SerializeField] PressArea _pauseButton;
        [Tooltip("Nút giữ để nhảy trên điện thoại")] [SerializeField] ThrowButtonView _runButton;

        readonly List<LightRunnerView> _views = new List<LightRunnerView>();
        readonly List<Image> _lines = new List<Image>();
        Vector2 _size;
        bool _touch, _laidTouch;
        int _me, _light = -1;
        float _from, _to, _pop;
        Coroutine _toastAnim;

        public event Action PauseRequested;
        public IReadOnlyList<LightRunnerView> Runners => _views;
        /// <summary>Đang giữ nút nhảy trên màn hình.</summary>
        public bool Held => _runButton.isActiveAndEnabled && _runButton.Held;

        void Awake() => _pauseButton.Click += () => PauseRequested?.Invoke();

        /* ---------- dựng, xếp chỗ ---------- */
        public void Build(IList<(string name, CharacterData look, LightPosesSO pose)> players, int me)
        {
            _me = me;
            for (int i = 0; i < players.Count; i++)
            {
                var v = Instantiate(_runnerPrefab, _runners);
                v.name = "Runner " + i;
                v.Setup(i, players[i].name, players[i].look, players[i].pose, i == me, _tags);
                _views.Add(v);
                if (i > 0) { var l = Instantiate(_laneLine, _laneLine.transform.parent); l.transform.SetSiblingIndex(_laneLine.transform.GetSiblingIndex()); _lines.Add(l); }
            }
            _laneLine.gameObject.SetActive(false);
            _myLane.gameObject.SetActive(me >= 0);
            foreach (var l in _lamps) l.color = new Color(1, 1, 1, 0);
            _tint.color = Color.clear;
            _toast.gameObject.SetActive(false); _key.gameObject.SetActive(false); _runButton.gameObject.SetActive(false); _time.gameObject.SetActive(false);
            SetWatching(false); Hint("");
            Canvas.ForceUpdateCanvases();
            Layout();
        }

        void Update()
        {
            Layout();
            float dt = Time.deltaTime;
            foreach (var v in _views)
            {
                v.Step(dt);
                var p = v.Rect.anchoredPosition;
                v.Rect.anchoredPosition = new Vector2(Mathf.Lerp(_from, _to, v.Shown), p.y);
            }
            _pop = Mathf.MoveTowards(_pop, 0, dt * 4);
            _box.localScale = Vector3.one * (1 + .12f * _pop);
            for (int i = 0; i < _lamps.Length; i++)
            {
                float a = Mathf.MoveTowards(_lamps[i].color.a, i == _light ? 1 : 0, dt * 14);
                _lamps[i].color = new Color(1, 1, 1, a);
                _lamps[i].rectTransform.localScale = Vector3.one * (1 + (i == _light ? .12f * _pop : 0));
            }
            if (_light >= 0) _tint.color = Color.Lerp(_tint.color, _tints[_light], 1 - Mathf.Exp(-dt * 16));
        }

        void Layout()
        {
            var full = _stage.rect.size;
            if (_views.Count == 0 || full.x <= 0 || full == _size && _touch == _laidTouch) return;
            _size = full; _laidTouch = _touch;
            bool wide = full.x >= full.y;
            int n = _views.Count;
            float bottom = -full.y / 2 + (_touch && !wide ? 510 : 26);
            float top = _background.localPosition.y + _background.rect.height * (_groundTop - _background.pivot.y);
            // ít người thì các làn không giãn quá xa
            float lane = Mathf.Min((top - bottom) / n, wide ? full.y * .2f : full.x * .22f);
            float mid = (top + bottom) / 2; top = mid + lane * n / 2; bottom = mid - lane * n / 2;
            float h = Mathf.Min(lane * (n > 5 ? 1.75f : 1.45f), wide ? full.y * .25f : full.x * .27f), s = h / LightRunnerView.DesignHeight, w = s * LightRunnerView.DesignWidth;

            float notchL = Screen.width > 0 ? Screen.safeArea.xMin / Screen.width * full.x : 0, notchR = Screen.width > 0 ? (1 - Screen.safeArea.xMax / Screen.width) * full.x : 0;
            float left = -full.x / 2 + 22 + notchL, right = full.x / 2 - 22 - notchR - (_touch && wide ? 290 : 0);
            float tagScale = Mathf.Min(1, lane * .72f / 48), tagWide = wide ? 236 : 186, tagW = tagWide * tagScale;
            _from = left + tagW + 12 + w / 2;
            _to = right - w / 2;
            float startX = _from + w / 2 + 12, finishW = Mathf.Min(w * .62f, lane * n * 168 / 965f), finishX = _to - w / 2 - finishW / 2 + 6;

            for (int i = 0; i < n; i++)
            {
                float foot = top - lane * (i + 1) + lane * .14f;
                _views[i].Rect.localScale = Vector3.one * s;
                _views[i].Rect.anchoredPosition = new Vector2(Mathf.Lerp(_from, _to, _views[i].Shown), foot);
                _views[i].Tag.sizeDelta = new Vector2(tagWide, _views[i].Tag.sizeDelta.y);
                _views[i].Tag.localScale = Vector3.one * tagScale;
                _views[i].Tag.anchoredPosition = new Vector2(left + tagW / 2, top - lane * (i + .5f));
                if (i > 0) Strip(_lines[i - 1].rectTransform, (left + right) / 2, top - lane * i, right - left, 5);
                if (i == _me) Strip(_myLane, (left + right) / 2, top - lane * (i + .5f), right - left + 20, lane);
            }
            Strip(_start, startX, mid, Mathf.Max(8, w * .09f), lane * n);
            // hình vạch đích có viền trong suốt quanh mép: phóng ra cho phần nhìn thấy khít đường đua
            Strip(_finish, finishX, mid, finishW * 192 / 168, lane * n * 1024 / 965);
        }

        static void Strip(RectTransform r, float x, float y, float w, float h) { r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }

        /* ---------- đèn ---------- */
        public void SetLight(LightColor c)
        {
            _light = (int)c; _pop = 1;
            if (c == LightColor.Green) foreach (var v in _views) v.Wake();
        }

        /// <summary>Hết màn: tắt đèn, cất nút.</summary>
        public void Finish()
        {
            _tints[(int)LightColor.Red] = _tints[(int)LightColor.Yellow] = Color.clear;
            _key.gameObject.SetActive(false); _runButton.gameObject.SetActive(false); _time.gameObject.SetActive(false);
        }

        /// <summary>Đếm ngược mười giây cuối.</summary>
        public void ShowTime(int seconds)
        {
            bool on = seconds > 0 && seconds <= 10;
            if (_time.gameObject.activeSelf != on) _time.gameObject.SetActive(on);
            if (on) _time.text = seconds.ToString();
        }

        /* ---------- chữ, nút ---------- */
        public void ShowControls(bool touch, bool button, bool key, bool held)
        {
            _touch = touch;
            if (_runButton.gameObject.activeSelf != button) _runButton.gameObject.SetActive(button);
            if (button) _runButton.SetReady(true);
            key &= !_time.gameObject.activeSelf;
            if (_key.gameObject.activeSelf != key) _key.gameObject.SetActive(key);
            if (key) _key.localScale = Vector3.one * (held ? .88f : _light == (int)LightColor.Green ? 1 + .06f * Mathf.Sin(Time.time * 9) : 1);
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
