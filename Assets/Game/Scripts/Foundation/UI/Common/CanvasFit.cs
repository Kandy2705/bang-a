using UnityEngine;
using UnityEngine.UI;

namespace Game.Foundation.UI.Common
{
    /// <summary>
    /// Giữ cho khung thiết kế luôn nằm trọn trong màn hình ở mọi tỉ lệ: màn ngang luôn đủ 1920×1080,
    /// màn dọc luôn đủ 1080×1920, chiều nào dư thì rộng thêm. Cỡ 16:9 giữ nguyên như thiết kế.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public class CanvasFit : MonoBehaviour
    {
        static readonly Vector2 Landscape = new Vector2(1920, 1080), Portrait = new Vector2(1080, 1920);

        Canvas _canvas;
        CanvasScaler _scaler;

        /// <summary>Gắn vào canvas gốc chứa <paramref name="inside"/> (gắn lúc chạy, không cần sửa scene).</summary>
        public static void Ensure(Component inside)
        {
            var canvas = inside != null ? inside.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            var root = canvas.rootCanvas.gameObject;
            if (root.GetComponent<CanvasScaler>() != null && root.GetComponent<CanvasFit>() == null) root.AddComponent<CanvasFit>();
        }

        void Awake() { _canvas = GetComponent<Canvas>(); _scaler = GetComponent<CanvasScaler>(); Fit(); }
        void Update() => Fit();

        void Fit()
        {
            var size = _canvas.renderingDisplaySize;
            if (size.x <= 0 || size.y <= 0) return;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _scaler.referenceResolution = size.x < size.y ? Portrait : Landscape;   // khớp cách AdaptiveRect chọn ngang / dọc
        }
    }
}
