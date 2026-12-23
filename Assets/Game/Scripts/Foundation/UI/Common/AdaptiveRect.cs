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
        float _width = -1, _height = -1, _shrink = 1;

        /// <summary>
        /// Đặt kích thước theo nội dung (danh sách, dòng chữ dài ngắn khác nhau) và giữ nguyên khi màn hình đổi hướng.
        /// Số âm: giữ theo thiết kế. landscapeShrink: thu nhỏ thêm khi màn ngang (danh sách quá dài). Khung neo ở mép trên thì không cho trồi quá mép trên màn hình.
        /// </summary>
        public static void SetSize(RectTransform rt, float width, float height, float landscapeShrink = 1)
        {
            var a = rt.GetComponent<AdaptiveRect>();
            if (a == null || a.Landscape.Scale == 0)
            {
                rt.sizeDelta = new Vector2(width < 0 ? rt.sizeDelta.x : width, height < 0 ? rt.sizeDelta.y : height);
                return;
            }
            a._width = width; a._height = height; a._shrink = landscapeShrink; a._applied = -1; a.Refresh();
        }

        /// <summary>Cỡ thiết kế của khung ở hướng màn hình hiện tại, để hiệu ứng phóng to thu nhỏ nhân vào.</summary>
        public static float ScaleOf(RectTransform rt)
        {
            var a = rt.GetComponent<AdaptiveRect>();
            if (a == null || a.Landscape.Scale == 0) return 1;
            a.Refresh();
            float s = a._applied == 1 ? a.Portrait.Scale : a.Landscape.Scale;
            return s == 0 ? 1 : s;
        }

        const float TopMargin = 30;

        void ApplySize(RectTransform rt)
        {
            if (_applied == 0 && _shrink != 1) rt.localScale *= _shrink;
            if (_width >= 0) rt.sizeDelta = new Vector2(_width, rt.sizeDelta.y);
            if (_height < 0) return;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, _height);
            if (rt.anchorMin.y < 1 || rt.pivot.y >= 1) return;
            float over = rt.anchoredPosition.y + _height * (1 - rt.pivot.y) * rt.localScale.y + TopMargin;
            if (over > 0) rt.anchoredPosition -= new Vector2(0, over);
        }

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
            ApplySize((RectTransform)transform);
        }
    }
}
