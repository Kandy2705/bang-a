using System;
using Game.Foundation.Tween;
using Game.Foundation.UI.Common;
using UnityEngine;

namespace Game.Features.BombPass
{
    /// <summary>Nút to trên màn hình điện thoại: chuyền bom sang một bên, mở khiên, kéo dây, giữ để nhảy. Chưa bấm được thì mờ.</summary>
    public class ThrowButtonView : MonoBehaviour
    {
        [SerializeField] PressArea _press;
        [SerializeField] RectTransform _face;
        [SerializeField] CanvasGroup _group;
        [SerializeField] float _idleAlpha = .4f;

        public event Action Pressed;
        public bool Ready { get; private set; }
        /// <summary>Ngón tay còn đang giữ nút.</summary>
        public bool Held { get; private set; }
        /// <summary>Cần bấm ngay: nút phập phồng.</summary>
        public bool Urgent { get; set; }
        float _pop = 1;

        void Awake()
        {
            _press.Quiet = true;
            _press.Down += () =>
            {
                if (!Ready) return;
                Held = true;
                Tweener.Run(200, k => _pop = 1 - .12f * Mathf.Sin(k * Mathf.PI), () => _pop = 1, this);
                Pressed?.Invoke();
            };
            _press.Up += () => Held = false;
        }

        void OnDisable() => Held = false;
        void OnApplicationFocus(bool on) { if (!on) Held = false; }

        void OnEnable() => _pop = 1;
        void Update() => _face.localScale = Vector3.one * (_pop * (Urgent ? 1.08f + .06f * Mathf.Sin(Time.time * 18) : 1));

        public void SetReady(bool on) { Ready = on; _group.alpha = on ? 1 : _idleAlpha; }
    }
}
