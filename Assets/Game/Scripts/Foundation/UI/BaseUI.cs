using System;
using Game.Foundation.Tween;
using UnityEngine;

namespace Game.Foundation.UI
{
    /// <summary>Gốc của mọi màn hình UI dạng prefab. Mở và đóng có hiệu ứng.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class BaseUI : MonoBehaviour
    {
        [SerializeField] protected RectTransform _content;
        [SerializeField] bool _popAnimation = true;

        CanvasGroup _group;
        public EAssetUI Id { get; internal set; }
        public bool IsOpen { get; private set; }
        public event Action<BaseUI> Closed;

        protected CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        public virtual void Show()
        {
            gameObject.SetActive(true);
            IsOpen = true;
            Group.interactable = Group.blocksRaycasts = true;
            Group.alpha = 0;
            Tweener.Run(220, k =>
            {
                Group.alpha = k;
                if (_popAnimation && _content != null) _content.localScale = Vector3.one * Tweener.Keys(Tweener.EaseOut(k), new[] { 0, .7f, 1 }, new[] { .85f, 1.04f, 1f });
            }, null, this, unscaled: true);
        }

        public virtual void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Group.interactable = Group.blocksRaycasts = false;
            Tweener.Run(160, k =>
            {
                if (IsOpen) return;   // vừa đóng đã mở lại: thôi, để hiệu ứng mở chạy
                Group.alpha = 1 - k;
                if (_popAnimation && _content != null) _content.localScale = Vector3.one * (1 - .08f * k);
            }, () => { if (IsOpen) return; gameObject.SetActive(false); Closed?.Invoke(this); }, this, unscaled: true);
        }
    }
}
