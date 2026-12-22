using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    public enum ETimerKind { Aim, Aa }

    /// <summary>Vòng tròn đếm ngược giữa sàn: 5 giây chọn người (vàng) hoặc cửa sổ bấm Á (xanh → đỏ).</summary>
    public class TimerView : MonoBehaviour
    {
        [SerializeField] CanvasGroup _group;
        [SerializeField] Image _progress;
        [SerializeField] TMP_Text _number;
        [SerializeField] TMP_Text _label;
        [SerializeField] RectTransform _icon;   // không dùng nữa, giữ để prefab cũ không báo thiếu
        [SerializeField] Color _aimColor = new Color(1f, .878f, .4f);

        ETimerKind _kind;
        float _size = 260;
        RectTransform Rt => (RectTransform)transform;

        void Awake() { _group.alpha = 0; }

        public void SetSize(float size)
        {
            _size = size;
            Rt.sizeDelta = new Vector2(size, size);
            _number.fontSize = size * (_kind == ETimerKind.Aim ? .36f : .3f);
            _label.fontSize = Mathf.Max(24, size * .14f);
            _label.rectTransform.anchoredPosition = new Vector2(0, -size * .64f);
        }

        public void Show(ETimerKind kind, string label)
        {
            _kind = kind; Label(label);
            SetSize(_size);
            Tweener.Run(260, k =>
            {
                _group.alpha = Mathf.Clamp01(k / .7f);
                Rt.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .7f, 1 }, new[] { .3f, 1.12f, 1f });
            }, null, this);
        }

        /// <summary>f: phần còn lại 1 → 0.</summary>
        public void Set(float f, float msLeft)
        {
            f = Mathf.Clamp01(f);
            _progress.fillAmount = f;
            if (_kind == ETimerKind.Aim)
            {
                _progress.color = _aimColor;
                _number.text = Mathf.Max(0, Mathf.CeilToInt(msLeft / 1000f)).ToString();
                _progress.rectTransform.localScale = Vector3.one;
            }
            else
            {
                _progress.color = Color.HSVToRGB(140f / 360f * f, .65f, .95f);
                _number.text = (Mathf.Max(0, msLeft) / 1000f).ToString("0.0");
                _progress.rectTransform.localScale = Vector3.one * (f < .35f ? 1 + .06f * Mathf.Sin(Time.time * 25) : 1);
            }
        }

        /// <summary>Không hiện chữ dưới vòng nữa (gợi ý trên-giữa màn hình đã nói ai đang ngắm).</summary>
        public void Label(string s) { _label.text = ""; _label.gameObject.SetActive(false); }

        public void Shake() => Tweener.Run(320, k => Rt.localEulerAngles = new Vector3(0, 0, Tweener.Keys(k, new[] { 0, .25f, .5f, .75f, 1 }, new[] { 0, 8, -8, 5, 0f })), null, this);

        public void Hide()
        {
            if (_group.alpha <= 0) return;
            float a0 = _group.alpha;
            Tweener.Run(250, k => { _group.alpha = a0 * (1 - k); Rt.localScale = Vector3.one * (1 - .3f * k); }, null, this);
        }
    }
}
