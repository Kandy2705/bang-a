#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Features.Online
{
    /// <summary>
    /// Trên trình duyệt, ô chữ của Unity không gõ được tiếng Việt có dấu, không dán được, và hay lỗi bàn phím điện thoại.
    /// Lớp này đặt một ô nhập thật của trình duyệt lên đúng chỗ ô chữ khi người chơi chạm vào, rồi chép chữ về.
    /// </summary>
    public class WebTextField : MonoBehaviour
    {
        [DllImport("__Internal")] static extern void BangA_Field(int id, float x, float y, float w, float h, int on, int limit, int upper, string text);
        [DllImport("__Internal")] static extern string BangA_FieldText(int id);

        static int _next = 1;
        static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        readonly Vector3[] _c = new Vector3[4];
        TMP_InputField _field;
        Canvas _canvas;
        bool _upper;
        int _id;

        public static void Attach(TMP_InputField field, bool upper = false)
        {
            if (field == null) return;
            WebGLInput.captureAllKeyboardInput = false;   // để ô của trình duyệt nhận được phím
            var w = field.gameObject.AddComponent<WebTextField>();
            w._field = field; w._upper = upper; w._id = _next++;
            field.readOnly = true;
        }

        void Update()
        {
            if (_field == null) return;
            var typed = BangA_FieldText(_id);
            if (typed != null) _field.text = _upper ? typed.ToUpperInvariant() : typed;
            Report(true);
        }

        void OnDisable() { if (_field != null) Report(false); }

        void Report(bool on)
        {
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            if (_canvas == null) return;
            var root = _canvas.rootCanvas;
            var cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            ((RectTransform)transform).GetWorldCorners(_c);
            var a = RectTransformUtility.WorldToScreenPoint(cam, _c[0]);
            var b = RectTransformUtility.WorldToScreenPoint(cam, _c[2]);
            float sw = Screen.width, sh = Screen.height;
            BangA_Field(_id, a.x / sw, 1 - b.y / sh, (b.x - a.x) / sw, (b.y - a.y) / sh,
                on && OnTop((a + b) / 2) ? 1 : 0, _field.characterLimit, _upper ? 1 : 0, _field.text ?? "");
        }

        /// <summary>Có hộp khác che lên thì chạm vào đó không được mở ô nhập.</summary>
        bool OnTop(Vector2 p)
        {
            var es = EventSystem.current;
            if (es == null) return true;
            Hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = p }, Hits);
            return Hits.Count > 0 && Hits[0].gameObject.transform.IsChildOf(transform);
        }
    }
}
#endif
