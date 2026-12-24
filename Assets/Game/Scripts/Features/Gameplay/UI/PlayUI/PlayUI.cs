using System;
using System.Collections.Generic;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>
    /// Lớp giao diện trong ván: nút tạm dừng, nút Á, bảng điểm bên trái, gợi ý trên cùng,
    /// thông báo ngắn. Điểm từng lượt chỉ hiện bằng chữ +1 / −1 bay trên sàn chơi (BoardView.Float).
    /// </summary>
    public class PlayUI : BaseUI
    {
        [SerializeField] TMP_Text _modeText;
        [SerializeField] PressArea _pauseButton;
        [SerializeField] RectTransform _aaButton;
        [SerializeField] PressArea _aaPress;
        [SerializeField] RectTransform _keyHint;
        [SerializeField] RectTransform _hint;
        [SerializeField] TMP_Text _hintText;
        [SerializeField] CanvasGroup _hintGroup;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;
        [SerializeField] CanvasGroup _toastGroup;
        [Header("Bảng điểm")]
        [SerializeField] RectTransform _scoreboard;
        [SerializeField] RectTransform _scoreRows;
        [SerializeField] ScoreRowView _scoreRowPrefab;
        [Tooltip("Màn dừng khi nào, đổi chữ khi hoà điểm thấp nhất")] [SerializeField] TMP_Text _goalText;
        [Tooltip("Phần đầu bảng điểm và lề dưới")] [SerializeField] float _scoreboardPad = 114;
        [Header("Chơi theo màn")]
        [SerializeField] TMP_Text _roundText;
        [Tooltip("Hiện thay nút Á khi bạn đã bị loại và đang ngồi xem")] [SerializeField] GameObject _watching;
        [Header("Popup kết quả lượt (đã bỏ, luôn ẩn)")]
        [SerializeField] CanvasGroup _result;

        public event Action PauseRequested;
        public event Action PressA;
        /// <summary>Chạm vào một dòng bảng điểm (thứ tự người chơi trong SetScores).</summary>
        public event Action<int> PlayerRowClicked;

        readonly List<ScoreRowView> _rows = new List<ScoreRowView>();

        void Awake()
        {
            _pauseButton.Click += () => PauseRequested?.Invoke();
            MicButton.Ensure((RectTransform)_pauseButton.transform, -130);
            _aaPress.Down += Press; _aaPress.Quiet = true;
            _hintGroup.alpha = 0; _toastGroup.alpha = 0;
            if (_result != null) _result.gameObject.SetActive(false);
        }

        void Press()
        {
            PressFeedback();
            PressA?.Invoke();
        }

        /// <summary>Nút Á co 0.92 rồi nảy về.</summary>
        public void PressFeedback() => Tweener.Run(220, k => _aaButton.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .35f, .7f, 1 }, new[] { 1, .92f, 1.04f, 1f }), () => _aaButton.localScale = Vector3.one, _aaButton);

        public void SetMode(string s) => _modeText.text = s;

        /// <summary>"Màn 2/5".</summary>
        public void SetRound(string s) => _roundText.text = s;

        /// <summary>Đang ngồi xem: không có nút Á.</summary>
        public void SetWatching(bool on) { _watching.SetActive(on); _aaButton.gameObject.SetActive(!on); }

        public void SetGoal(int points, bool tie) => _goalText.text = tie
            ? "<color=#FFD23F>Hoà thấp nhất!</color>\nChơi tiếp cho rõ ai thua"
            : $"Màn dừng khi có\nngười đủ <color=#FFD23F>{points} điểm</color>";

        /// <summary>Nút Á luôn hiện; máy tính thêm gợi ý phím Space nhỏ bên dưới.</summary>
        public void SetLayout(bool touch, float s, Vector2 toastAnchor)
        {
            _keyHint.gameObject.SetActive(!touch);
            _toast.anchoredPosition = toastAnchor;
        }

        /// <summary>Chỉ chủ phòng thấy nút tạm dừng.</summary>
        public void SetPauseVisible(bool on) => _pauseButton.gameObject.SetActive(on);

        /* ---------- bảng điểm ---------- */
        public void SetScores(IList<(Sprite avatar, int score, bool me)> list)
        {
            while (_rows.Count < list.Count)
            {
                int row = _rows.Count;
                var view = Instantiate(_scoreRowPrefab, _scoreRows);
                view.Clicked += () => { if (row < _rowPlayer.Count) PlayerRowClicked?.Invoke(_rowPlayer[row]); };
                _rows.Add(view);
            }
            int best = int.MinValue, low = int.MaxValue;
            foreach (var r in list) { best = Mathf.Max(best, r.score); low = Mathf.Min(low, r.score); }
            // xếp theo điểm giảm dần
            var order = new List<int>();
            for (int i = 0; i < list.Count; i++) order.Add(i);
            order.Sort((a, b) => list[b].score != list[a].score ? list[b].score.CompareTo(list[a].score) : a.CompareTo(b));
            _rowPlayer.Clear(); _rowPlayer.AddRange(order);
            for (int k = 0; k < _rows.Count; k++)
            {
                _rows[k].gameObject.SetActive(k < list.Count);
                if (k >= list.Count) continue;
                var r = list[order[k]];
                _rows[k].Bind(r.avatar, r.score, r.score == low && low < best, r.me);
            }
            AdaptiveRect.SetSize(_scoreboard, -1, _scoreboardPad + 50 * list.Count);
        }

        readonly List<int> _rowPlayer = new List<int>();   // dòng thứ k đang hiện người chơi nào

        /// <summary>Gắn biểu tượng mic cho từng dòng bảng điểm.</summary>
        public void SetVoices(Func<int, (string id, bool mic)> of)
        {
            for (int k = 0; k < _rowPlayer.Count && k < _rows.Count; k++)
            {
                var v = of(_rowPlayer[k]);
                _rows[k].SetVoice(v.id, v.mic);
            }
        }

        /* ---------- gợi ý, thông báo ---------- */
        static void Fit(RectTransform box, TMP_Text t, float padX, float padY)
        {
            var size = t.GetPreferredValues(t.text);
            AdaptiveRect.SetSize(box, size.x + padX, size.y + padY);
        }

        public void Hint(string rich)
        {
            if (string.IsNullOrEmpty(rich)) { _hintGroup.alpha = 0; return; }
            _hintText.text = rich;
            Fit(_hint, _hintText, 90, 34);
            _hintGroup.alpha = 1;
        }

        public void Toast(string rich, float ms = 1500)
        {
            _toastText.text = rich;
            Fit(_toast, _toastText, 100, 40);
            Tweener.Run(ms, k =>
            {
                float sc = Tweener.Keys(k, new[] { 0, .12f, .2f, .88f, 1 }, new[] { 0, 1.1f, 1, 1, 0f });
                _toast.localScale = Vector3.one * sc;
                _toastGroup.alpha = sc > .01f ? 1 : 0;
            }, null, _toast);
        }
    }
}
