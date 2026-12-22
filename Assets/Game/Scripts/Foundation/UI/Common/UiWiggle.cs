using UnityEngine;
using UnityEngine.UI;

namespace Game.Foundation.UI.Common
{
    /// <summary>Hoạt ảnh trang trí lặp: nhún (scale Y), lắc (xoay), nhấp nháy (alpha), nảy (lên xuống), xoay tròn.</summary>
    public class UiWiggle : MonoBehaviour
    {
        public enum EMode { Bob, Sway, Twinkle, Bounce, Spin }

        public EMode Mode = EMode.Bob;
        [Tooltip("Biên độ: Bob/Twinkle theo tỉ lệ, Sway/Spin theo độ (Spin: độ mỗi giây), Bounce theo px")] public float Amount = .03f;
        [Tooltip("Chu kỳ (giây)")] public float Period = 1.2f;
        [Tooltip("Lệch nhịp (0..1)")] public float Phase;

        RectTransform _rt;
        Graphic _g;
        Vector2 _base;

        void Awake()
        {
            _rt = (RectTransform)transform;
            _g = GetComponent<Graphic>();
            _base = _rt.anchoredPosition;
        }

        void Update()
        {
            float t = Time.unscaledTime / Mathf.Max(.01f, Period) + Phase;
            float s = Mathf.Sin(t * Mathf.PI * 2);
            switch (Mode)
            {
                case EMode.Bob: _rt.localScale = new Vector3(1, 1 - Amount * (s * .5f + .5f), 1); break;
                case EMode.Sway: _rt.localEulerAngles = new Vector3(0, 0, Amount * s); break;
                case EMode.Twinkle:
                    if (_g != null) { var c = _g.color; c.a = 1 - Amount * (s * .5f + .5f); _g.color = c; }
                    _rt.localScale = Vector3.one * (1 + .1f * s);
                    break;
                case EMode.Bounce: _rt.anchoredPosition = _base + new Vector2(0, Amount * Mathf.Abs(s)); break;
                case EMode.Spin: _rt.localEulerAngles = new Vector3(0, 0, -Amount * Time.unscaledTime); break;
            }
        }
    }
}
