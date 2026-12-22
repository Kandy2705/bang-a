using System;
using UnityEngine;

namespace Game.Foundation.UI.Common
{
    /// <summary>
    /// Đổi vị trí/kích thước một RectTransform theo hướng màn hình (ngang / dọc).
    /// Giá trị ngang lấy từ chính RectTransform lúc dựng; giá trị dọc đặt trong <see cref="Portrait"/>.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public class AdaptiveRect : MonoBehaviour
    {
        [Serializable]
        public struct Pose
        {
            public Vector2 AnchorMin, AnchorMax, Pivot, Position, Size;
            public float Scale;

            public static Pose Of(RectTransform rt) => new Pose
            {
                AnchorMin = rt.anchorMin, AnchorMax = rt.anchorMax, Pivot = rt.pivot,
                Position = rt.anchoredPosition, Size = rt.sizeDelta, Scale = rt.localScale.x,
            };

            public void Apply(RectTransform rt)
            {
                rt.anchorMin = AnchorMin; rt.anchorMax = AnchorMax; rt.pivot = Pivot;
                rt.anchoredPosition = Position; rt.sizeDelta = Size;
                rt.localScale = Vector3.one * (Scale == 0 ? 1 : Scale);
            }
        }

        public Pose Landscape;
        public Pose Portrait;

        int _applied = -1;

        void OnEnable() { _applied = -1; Refresh(); }
        void Update() => Refresh();

        void Refresh()
        {
            if (Landscape.Scale == 0) return;   // chưa gán pose (vừa AddComponent) → không đụng vào rect
            var parent = transform.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform as RectTransform : parent;
            if (root == null) return;
            var r = root.rect;
            int portrait = r.width < r.height ? 1 : 0;
            if (portrait == _applied) return;
            _applied = portrait;
            (portrait == 1 ? Portrait : Landscape).Apply((RectTransform)transform);
        }
    }
}
