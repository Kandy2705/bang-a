using Game.Foundation.Tween;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    /// <summary>Chữ "Á" trên đầu: xanh khi bấm đúng, đỏ khi sai. Bật 0 → 1.2 → 1, bay lên 30px, mờ sau 0.8 giây.</summary>
    public class ShoutFxView : MonoBehaviour
    {
        [SerializeField] Image _image;
        [SerializeField] Sprite _green;
        [SerializeField] Sprite _red;
        [SerializeField] CanvasGroup _group;

        public void Play(float s, bool correct = true)
        {
            var rt = (RectTransform)transform;
            _image.sprite = correct ? _green : _red;
            rt.sizeDelta = Vector2.one * s * 170f / 300f;
            float rise = 30f * s / 300f;
            var basePos = rt.anchoredPosition;
            Tweener.Run(1100, k =>
            {
                float t = k * 1100;
                rt.localScale = Vector3.one * (t < 250 ? Tweener.Keys(t / 250, new[] { 0, .6f, 1 }, new[] { 0, 1.2f, 1f }) : 1);
                rt.anchoredPosition = basePos + new Vector2(0, rise * Tweener.EaseOut(Mathf.Min(1, t / 800)));
                _group.alpha = t < 800 ? 1 : 1 - (t - 800) / 300;
            }, () => Destroy(gameObject), this);
        }
    }
}
