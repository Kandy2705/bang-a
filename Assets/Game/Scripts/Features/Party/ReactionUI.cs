using System;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>
    /// Lớp thả cảm xúc nằm trên mọi màn chơi: người đang xem có hàng nút, còn hình bay lên thì cả phòng đều thấy.
    /// Chỗ trống của lớp này không chặn chạm, nên người đang chơi bấm xuyên qua bình thường.
    /// </summary>
    public class ReactionUI : BaseUI
    {
        [Tooltip("Hàng nút, chỉ người đang xem mới có")] [SerializeField] GameObject _bar;
        [SerializeField] PressArea[] _buttons;
        [Tooltip("Cùng thứ tự với nút. Thêm hình thì sửa NetConst.Reactions")] [SerializeField] Sprite[] _icons;
        [Tooltip("Chỗ hình bay lên")] [SerializeField] RectTransform _flyArea;
        [Tooltip("Mẫu một hình bay: hình và tên người thả")] [SerializeField] CanvasGroup _flyPrefab;
        [SerializeField] float _rise = 290, _flyMs = 2200;

        /// <summary>Bấm một nút: hình thứ mấy.</summary>
        public event Action<int> Picked;
        float _nextAt;
        int _count;

        void Awake()
        {
            _flyPrefab.gameObject.SetActive(false);
            for (int i = 0; i < _buttons.Length; i++)
            {
                int kind = i;
                _buttons[i].Quiet = true;
                _buttons[i].Down += () => Pick(kind);
            }
        }

        public void SetWatching(bool on) => _bar.SetActive(on);

        void Pick(int kind)
        {
            if (Time.unscaledTime < _nextAt) return;
            _nextAt = Time.unscaledTime + Online.Shared.NetConst.ReactGapMs / 1000f + .05f;
            var b = _buttons[kind].transform;
            Tweener.Run(200, k => b.localScale = Vector3.one * (1 - .14f * Mathf.Sin(k * Mathf.PI)), null, b, unscaled: true);
            Picked?.Invoke(kind);
        }

        public void Fly(int kind, string rich)
        {
            if (kind < 0 || kind >= _icons.Length) return;
            var f = Instantiate(_flyPrefab, _flyArea);
            f.gameObject.SetActive(true);
            f.GetComponentInChildren<Image>(true).sprite = _icons[kind];
            f.GetComponentInChildren<TMP_Text>(true).text = rich;
            var rt = (RectTransform)f.transform;
            float x = (_count++ % 3 - 1) * 50, phase = UnityEngine.Random.value * 6;   // nhiều người thả cùng lúc thì so le nhau
            Tweener.Run(_flyMs, k =>
            {
                rt.anchoredPosition = new Vector2(x + 22 * Mathf.Sin(phase + k * 6), _rise * Tweener.EaseOut(k));
                rt.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .08f, .14f, 1 }, new[] { .3f, 1.2f, 1, 1 });
                f.alpha = k < .7f ? 1 : (1 - k) / .3f;
            }, () => Destroy(f.gameObject), f, unscaled: true);
        }
    }
}
