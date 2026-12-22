using System;
using System.Collections.Generic;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>
    /// Màn thắng: nền, tia sáng xoay, vương miện, nguyệt quế, tiêu đề, người thắng nhún,
    /// phụ đề điểm, bảng xếp hạng, Chơi lại và Về menu, pháo giấy.
    /// </summary>
    public class ResultUI : BaseUI
    {
        [SerializeField] RectTransform _winner;
        [SerializeField] Image _winnerBody;
        [SerializeField] TMP_Text _title;
        [SerializeField] RectTransform _sunburst;
        [SerializeField] RectTransform _crown;
        [SerializeField] RectTransform _laurelLeft;
        [SerializeField] RectTransform _laurelRight;
        [SerializeField] RectTransform _rankList;
        [SerializeField] RankItemView _rankItemPrefab;
        [SerializeField] TMP_Text _stats;
        [SerializeField] ChunkyButton _againButton;
        [SerializeField] ChunkyButton _menuButton;
        [SerializeField] RectTransform _confettiLayer;
        [SerializeField] Image _confettiPrefab;
        [SerializeField] Sprite[] _confettiShapes;

        public event Action AgainRequested, MenuRequested;

        Vector2 _crownBase;

        void Awake()
        {
            _againButton.Clicked += () => AgainRequested?.Invoke();
            _menuButton.Clicked += () => MenuRequested?.Invoke();
            _crownBase = _crown.anchoredPosition;
        }

        void Update()
        {
            HugTitle();
            float t = Time.unscaledTime;
            _sunburst.localEulerAngles = new Vector3(0, 0, -t * 8);
            // nhún mạnh hơn lúc ngồi thường
            _winner.localScale = new Vector3(1 + .03f * Mathf.Sin(t * 6), 1 - .06f * (Mathf.Sin(t * 6) * .5f + .5f), 1);
            _crown.anchoredPosition = _crownBase + new Vector2(0, 10 * Mathf.Abs(Mathf.Sin(t * 3)));
        }

        public override void Show()
        {
            base.Show();
            Tweener.Run(450, k => _title.rectTransform.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .6f, 1 }, new[] { 0, 1.15f, 1f }), null, this, unscaled: true);
        }

        /// <summary>ranking: tên, ảnh đầu, điểm (đã xếp). subtitle: "Chạm 15 điểm trước!".</summary>
        /// <summary>Hai nhánh lá ôm sát hai bên chữ "… đã thắng!" (tên dài ngắn khác nhau).</summary>
        void HugTitle()
        {
            if (_laurelLeft == null || _laurelRight == null || _title == null) return;
            float half = _title.textBounds.size.x / 2;
            if (half <= 0 || half > 2000) return;
            float x = _title.rectTransform.anchoredPosition.x;
            float gap = _laurelLeft.rect.width * Mathf.Abs(_laurelLeft.localScale.x) * .5f + 12;
            _laurelLeft.anchoredPosition = new Vector2(x - half - gap, _laurelLeft.anchoredPosition.y);
            _laurelRight.anchoredPosition = new Vector2(x + half + gap, _laurelRight.anchoredPosition.y);
        }

        public void Bind(string titleRich, CharacterData winner, IList<(string name, Sprite avatar, int score)> ranking, string subtitle)
        {
            if (winner != null) _winnerBody.sprite = winner.Win != null ? winner.Win : winner.Gun != null ? winner.Gun : winner.Normal;
            _title.text = titleRich;
            foreach (Transform ch in _rankList) Destroy(ch.gameObject);
            for (int i = 0; i < ranking.Count; i++)
            {
                var row = Instantiate(_rankItemPrefab, _rankList);
                row.Bind(i + 1, ranking[i].name, ranking[i].avatar, ranking[i].score, i == 0);
            }
            _stats.text = subtitle;
        }

        public void Confetti(Color[] colors)
        {
            var area = _confettiLayer.rect;
            for (int i = 0; i < 60; i++)
            {
                var c = Instantiate(_confettiPrefab, _confettiLayer);
                if (_confettiShapes != null && _confettiShapes.Length > 0) c.sprite = _confettiShapes[i % _confettiShapes.Length];
                c.color = Color.white;   // mảnh pháo giấy đã có màu sẵn
                float x = UnityEngine.Random.Range(-.5f, .5f) * area.width, top = area.height / 2 + 30;
                float spin = UnityEngine.Random.Range(-720f, 720f), delay = UnityEngine.Random.Range(0, 900f), dur = UnityEngine.Random.Range(2200, 3800f);
                float sway = UnityEngine.Random.Range(30f, 90f);
                c.rectTransform.anchoredPosition = new Vector2(x, top);
                Tweener.Run(dur + delay, k =>
                {
                    float kk = Mathf.Clamp01((k * (dur + delay) - delay) / dur);
                    c.rectTransform.anchoredPosition = new Vector2(x + Mathf.Sin(kk * 9) * sway, top - kk * (area.height + 80));
                    c.rectTransform.localEulerAngles = new Vector3(0, 0, spin * kk);
                }, () => Destroy(c.gameObject), c, unscaled: true);
            }
        }
    }
}
