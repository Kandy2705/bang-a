using System;
using System.Collections.Generic;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>
    /// Hết các màn. Hai prefab dùng chung lớp này: WinnerUI khi còn một người (_single), SurvivorsUI khi nhiều người cùng trụ lại (_grid).
    /// </summary>
    public class WinnersUI : BaseUI
    {
        [SerializeField] TMP_Text _title;
        [SerializeField] ChunkyButton _again;
        [SerializeField] ChunkyButton _lobby;
        [Header("Một người thắng")]
        [SerializeField] Image _single;
        [Header("Nhiều người trụ lại")]
        [Tooltip("Khung chứa, kéo để đổi chỗ")] [SerializeField] RectTransform _area;
        [Tooltip("Lưới nằm trong khung, tự thu nhỏ cho vừa khi đông người")] [SerializeField] CenteredGrid _grid;

        public event Action AgainRequested, LobbyRequested;

        string _againText;
        bool _host = true;
        int _count;
        Vector2 _fitted;

        void Awake()
        {
            _againText = _again.Label.text;
            _again.Clicked += () => { if (_host) AgainRequested?.Invoke(); };
            _lobby.Clicked += () => LobbyRequested?.Invoke();
        }

        public void Bind(string title, IList<(string name, Sprite body)> people)
        {
            _title.text = title;
            _count = people.Count; _fitted = Vector2.zero;
            if (_single != null) { _single.sprite = people[0].body; return; }
            var row = _grid.transform;
            while (row.childCount < people.Count) Instantiate(row.GetChild(0), row);
            for (int i = 0; i < row.childCount; i++)
            {
                var c = row.GetChild(i);
                c.gameObject.SetActive(i < people.Count);
                if (i >= people.Count) continue;
                c.Find("Body").GetComponent<Image>().sprite = people[i].body;
                c.Find("NameTag/Name").GetComponent<TMP_Text>().text = people[i].name;
            }
            Fit();
        }

        public override void Show()
        {
            base.Show();
            var t = _title.rectTransform;
            Tweener.Run(450, k => t.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .6f, 1 }, new[] { 0, 1.15f, 1f }), null, this, unscaled: true);
        }

        /// <summary>Chỉ chủ phòng chơi lại được; người khác thấy nút xám báo đang chờ.</summary>
        public void SetHost(bool host)
        {
            _host = host;
            _again.SetText(host ? _againText : "Chờ chủ phòng");
            _again.SetFill(host ? Color.white : new Color(.78f, .78f, .78f));
        }

        void LateUpdate() => Fit();

        /// <summary>Tìm cỡ lớn nhất mà mọi người vẫn nằm vừa trong khung.</summary>
        void Fit()
        {
            if (_grid == null || _count == 0) return;
            var size = _area.rect.size;
            if (size.x <= 0 || size.y <= 0 || size == _fitted) return;
            _fitted = size;
            float best = .1f;
            for (int cols = 1; cols <= _count; cols++)
            {
                int rows = Mathf.CeilToInt(_count / (float)cols);
                float w = cols * _grid.Cell.x + (cols - 1) * _grid.Spacing.x, h = rows * _grid.Cell.y + (rows - 1) * _grid.Spacing.y;
                best = Mathf.Max(best, Mathf.Min(1, Mathf.Min(size.x / w, size.y / h)));
            }
            var rt = (RectTransform)_grid.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size / best;
            rt.localScale = Vector3.one * best;
        }
    }
}
