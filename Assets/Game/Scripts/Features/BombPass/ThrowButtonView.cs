using System;
using Game.Foundation.Tween;
using Game.Foundation.UI.Common;
using UnityEngine;

namespace Game.Features.BombPass
{
    /// <summary>Nút to ở một bên màn hình điện thoại: chuyền bom sang bên đó. Chưa tới lượt hoặc bên đó bị chặn thì mờ.</summary>
    public class ThrowButtonView : MonoBehaviour
    {
        [SerializeField] PressArea _press;
        [SerializeField] RectTransform _face;
        [SerializeField] CanvasGroup _group;
        [SerializeField] float _idleAlpha = .4f;

        public event Action Pressed;
        public bool Ready { get; private set; }

        void Awake()
        {
            _press.Quiet = true;
            _press.Down += () =>
            {
                if (!Ready) return;
                Tweener.Run(200, k => _face.localScale = Vector3.one * (1 - .12f * Mathf.Sin(k * Mathf.PI)), () => _face.localScale = Vector3.one, _face);
                Pressed?.Invoke();
            };
        }

        public void SetReady(bool on) { Ready = on; _group.alpha = on ? 1 : _idleAlpha; }
    }
}
