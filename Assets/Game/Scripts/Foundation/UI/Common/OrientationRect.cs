using UnityEngine;
using UnityEngine.UI;

namespace Game.Foundation.UI.Common
{
    /// <summary>
    /// Vị trí riêng cho màn ngang và màn dọc, chỉnh tay được: đang xem khung ngang mà kéo thì lưu cho màn ngang,
    /// đang xem khung dọc mà kéo thì lưu cho màn dọc. (AdaptiveRect cũ không tự lưu, kéo xong bị trả về chỗ cũ.)
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public class OrientationRect : MonoBehaviour
    {
        public AdaptiveRect.Pose Landscape;
        public AdaptiveRect.Pose Portrait;

        int _applied = -1;

        void OnEnable() { _applied = -1; Refresh(); }
        void Update() => Refresh();

        public void Refresh()
        {
            if (Landscape.Scale == 0) return;   // chưa gán vị trí (vừa AddComponent)
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var screen = ((RectTransform)canvas.rootCanvas.transform).rect;
            if (screen.width <= 0 || screen.height <= 0) return;
            var rt = (RectTransform)transform;
            int now = screen.width < screen.height ? 1 : 0;
#if UNITY_EDITOR
            if (!Application.isPlaying && now == _applied) { Capture(rt, now); return; }
#endif
            if (now == _applied) return;
            _applied = now;
            Apply(rt, now == 1 ? Portrait : Landscape);
        }

        void Apply(RectTransform rt, AdaptiveRect.Pose pose)
        {
            if (AutoHeight) pose.Size.y = rt.sizeDelta.y;
            pose.Apply(rt);
        }

        /// <summary>Chiều cao do nội dung quyết định (danh sách dài ngắn tuỳ số người).</summary>
        bool AutoHeight => TryGetComponent<ContentSizeFitter>(out var f) && f.verticalFit != ContentSizeFitter.FitMode.Unconstrained;

#if UNITY_EDITOR
        void Capture(RectTransform rt, int now)
        {
            var saved = now == 1 ? Portrait : Landscape;
            var cur = AdaptiveRect.Pose.Of(rt);
            if (saved.Scale == 0) saved.Scale = 1;
            if (AutoHeight) cur.Size.y = saved.Size.y;
            if (Same(cur, saved)) return;
            // Chỉ lưu khi người dùng đang chọn chính vật này; còn lại là Unity nạp lại prefab thì đặt về đúng chỗ.
            if (!UnityEditor.Selection.Contains(gameObject)) { Apply(rt, saved); return; }
            if (now == 1) Portrait = cur; else Landscape = cur;
            UnityEditor.EditorUtility.SetDirty(this);
        }

        static bool Same(AdaptiveRect.Pose a, AdaptiveRect.Pose b) =>
            Near(a.AnchorMin, b.AnchorMin) && Near(a.AnchorMax, b.AnchorMax) && Near(a.Pivot, b.Pivot) &&
            Near(a.Position, b.Position) && Near(a.Size, b.Size) && Mathf.Abs(a.Scale - b.Scale) < .0005f;

        static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < .0001f;
#endif
    }
}
