using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    /// <summary>Chữ bay lên: +1, −1, Sai! và hình Chậm! (prefab Gameplay/Prefabs/Fx/FloatText).</summary>
    public class FloatTextView : MonoBehaviour
    {
        [SerializeField] TMP_Text _text;
        [SerializeField] CanvasGroup _group;
        [Tooltip("Hình chữ Chậm!, chỉnh to nhỏ bằng anchor của nó")]
        [SerializeField] Image _late;

        /// <summary>Bay lên cao bao nhiêu (theo S).</summary>
        public const float Rise = .5f;
        /// <summary>Lúc bật ra phóng to nhất bao nhiêu lần.</summary>
        public const float Pop = 1.35f;

        public void Play(string text, Color color, float fontSize, float s, float rise = Rise, float pop = Pop, float scale = 1)
        {
            ((RectTransform)transform).sizeDelta = new Vector2(s * 2, s);
            _text.text = text; _text.color = color; _text.fontSize = fontSize;
            Fly(s, rise, pop, scale);
        }

        /// <summary>Đổi sang hình chữ Chậm!, trả về bề ngang của hình.</summary>
        public float ShowLate(float s)
        {
            ((RectTransform)transform).sizeDelta = new Vector2(s * 2, s);
            _text.gameObject.SetActive(false);
            _late.gameObject.SetActive(true);
            return _late.rectTransform.rect.width;
        }

        /// <summary>Bay lên từ chỗ đang đứng rồi tự huỷ. rise: cao bao nhiêu (theo S), pop: lúc bật ra to mấy lần, scale: cỡ chung.</summary>
        public void Fly(float s, float rise = Rise, float pop = Pop, float scale = 1)
        {
            var rt = (RectTransform)transform;
            var basePos = rt.anchoredPosition;
            Tweener.Run(1300, k =>
            {
                float e = Tweener.EaseOut(k);
                float[] at = { 0, .18f, .4f, .75f, 1 };
                rt.anchoredPosition = basePos + new Vector2(0, -Tweener.Keys(e, at, new[] { 0, -.3f, -.5f, -.8f, -1f }) * rise * s);
                rt.localScale = Vector3.one * scale * Tweener.Keys(e, at, new[] { .3f, pop, 1, 1, .9f });
                _group.alpha = Tweener.Keys(e, at, new[] { 0, 1, 1, 1, 0f });
            }, () => Destroy(gameObject), this);
        }
    }
}
