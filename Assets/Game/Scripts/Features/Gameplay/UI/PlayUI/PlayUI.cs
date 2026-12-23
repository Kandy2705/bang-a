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
    /// thông báo ngắn và popup "Kết quả lượt này".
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
        [Header("Kết quả lượt")]
        [SerializeField] CanvasGroup _result;
        [SerializeField] RectTransform _resultPanel;
        [SerializeField] RectTransform _ribbon;
        [SerializeField] RectTransform _columns;
        [SerializeField] ResultColumnView _columnPrefab;
        [SerializeField] Image _dividerPrefab;
        [SerializeField] RectTransform _nobody;
        [SerializeField] Image _nobodyBody;
        [SerializeField] ChunkyButton _okButton;

        public event Action PauseRequested;
        public event Action PressA;
        /// <summary>Chạm vào một dòng bảng điểm (thứ tự người chơi trong SetScores).</summary>
        public event Action<int> PlayerRowClicked;

        readonly List<ScoreRowView> _rows = new List<ScoreRowView>();
        Coroutine _resultAnim;
        int _resultId;
        Vector2 _ribbonBase;

        void Awake()
        {
            _pauseButton.Click += () => PauseRequested?.Invoke();
            MicButton.Ensure((RectTransform)_pauseButton.transform, -130);
            _aaPress.Down += Press; _aaPress.Quiet = true;
            _okButton.Clicked += HideResult;
            _hintGroup.alpha = 0; _toastGroup.alpha = 0;
            _result.alpha = 0; _result.blocksRaycasts = false;
            _ribbonBase = _ribbon.anchoredPosition;
        }

        void Press()
        {
            PressFeedback();
            PressA?.Invoke();
        }

        /// <summary>Nút Á co 0.92 rồi nảy về.</summary>
        public void PressFeedback() => Tweener.Run(220, k => _aaButton.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .35f, .7f, 1 }, new[] { 1, .92f, 1.04f, 1f }), () => _aaButton.localScale = Vector3.one, _aaButton);

        public void SetMode(string s) => _modeText.text = s;

        /// <summary>Nút Á luôn hiện; máy tính thêm gợi ý phím Space nhỏ bên dưới.</summary>
        public void SetLayout(bool touch, float s, Vector2 toastAnchor)
        {
            _keyHint.gameObject.SetActive(!touch);
            _toast.anchoredPosition = toastAnchor;
        }

        /// <summary>Chỉ chủ phòng thấy nút tạm dừng.</summary>
        public void SetPauseVisible(bool on) => _pauseButton.gameObject.SetActive(on);

        /* ---------- bảng điểm ---------- */
        public void SetScores(IList<(string name, Sprite avatar, int score, bool me)> list)
        {
            while (_rows.Count < list.Count)
            {
                int row = _rows.Count;
                var view = Instantiate(_scoreRowPrefab, _scoreRows);
                view.Clicked += () => { if (row < _rowPlayer.Count) PlayerRowClicked?.Invoke(_rowPlayer[row]); };
                _rows.Add(view);
            }
            int best = int.MinValue;
            foreach (var r in list) best = Mathf.Max(best, r.score);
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
                _rows[k].Bind(r.name, r.avatar, r.score, k == 0 && best > 0, r.me);
            }
            AdaptiveRect.SetSize(_scoreboard, -1, 40 + 62 * list.Count, list.Count > 6 ? .8f : 1);   // đông người: thu lại để không đè lên người ngồi bên trái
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

        /* ---------- popup kết quả lượt ---------- */
        /// <summary>
        /// cols: những người dính điểm (hình, tên, điểm thay đổi, ghi chú khi 0 điểm). Rỗng thì hiện "Không ai dính!" với hình người bắn.
        /// Tự tắt sau ms; bấm OK để tắt sớm.
        /// </summary>
        public void ShowTurnResult(IList<(Sprite body, string name, int delta, string note)> cols, Sprite shooterBody, float ms = 1500)
        {
            foreach (Transform ch in _columns) Destroy(ch.gameObject);
            bool nobody = cols.Count == 0;
            _nobody.gameObject.SetActive(nobody);
            _columns.gameObject.SetActive(!nobody);
            if (nobody) _nobodyBody.sprite = shooterBody;
            for (int i = 0; i < cols.Count; i++)
            {
                if (i > 0) Instantiate(_dividerPrefab, _columns);
                var c = Instantiate(_columnPrefab, _columns);
                c.Bind(cols[i].body, cols[i].name, cols[i].delta, cols[i].note);
            }
            // nhiều cột thì thu cả hàng lại cho vừa khung (tối đa 8 người)
            var hl = _columns.GetComponent<HorizontalLayoutGroup>();
            float gap = hl != null ? hl.spacing : 0;
            float colW = ((RectTransform)_columnPrefab.transform).rect.width, divW = ((RectTransform)_dividerPrefab.transform).rect.width;
            int n = cols.Count;
            float total = n * colW + Mathf.Max(0, n - 1) * (divW + 2 * gap);
            if (_columnsWidth <= 0) _columnsWidth = _columns.rect.width;
            float avail = _columnsWidth;
            _columns.localScale = Vector3.one * (total > avail && total > 0 ? avail / total : 1f);
            if (total > avail) _columns.sizeDelta = new Vector2(total, _columns.sizeDelta.y);
            else _columns.sizeDelta = new Vector2(avail, _columns.sizeDelta.y);
            int id = ++_resultId;
            _result.blocksRaycasts = true;
            Tweener.Stop(_resultAnim);
            _resultAnim = Tweener.Run(250, k =>
            {
                _result.alpha = Mathf.Clamp01(k * 2);
                // ease-out back: 0.7 → 1.05 → 1
                _resultPanel.localScale = Vector3.one * AdaptiveRect.ScaleOf(_resultPanel) * Tweener.Keys(k, new[] { 0, .7f, 1 }, new[] { .7f, 1.05f, 1f });
                _ribbon.anchoredPosition = _ribbonBase + new Vector2(0, 40 * (1 - Tweener.EaseOut(k)));
            }, null, this);
            Tweener.Delay(ms, () => { if (id == _resultId) HideResult(); }, this);
        }

        float _columnsWidth;

        public void HideResult()
        {
            if (!_result.blocksRaycasts) return;
            _resultId++;
            _result.blocksRaycasts = false;
            Tweener.Stop(_resultAnim);
            float a0 = _result.alpha;
            _resultAnim = Tweener.Run(160, k => _result.alpha = a0 * (1 - k), null, this);
        }
    }
}
