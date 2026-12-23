using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    /// <summary>Chữ bay lên: +1, −1, Chậm!, Sai! (prefab Gameplay/Prefabs/Fx/FloatText).</summary>
    public class FloatTextView : MonoBehaviour
    {
        [SerializeField] TMP_Text _text;
        [SerializeField] CanvasGroup _group;

        /// <summary>Bay lên cao bao nhiêu (theo S).</summary>
        public const float Rise = .5f;

        public void Play(string text, Color color, float fontSize, float s)
        {
            var rt = (RectTransform)transform;
            _text.text = text; _text.color = color; _text.fontSize = fontSize;
            rt.sizeDelta = new Vector2(s * 2, s);
            var basePos = rt.anchoredPosition;
            Tweener.Run(1300, k =>
            {
                float e = Tweener.EaseOut(k);
                float[] at = { 0, .18f, .4f, .75f, 1 };
                rt.anchoredPosition = basePos + new Vector2(0, -Tweener.Keys(e, at, new[] { 0, -.15f, -.25f, -.4f, -Rise }) * s);
                rt.localScale = Vector3.one * Tweener.Keys(e, at, new[] { .3f, 1.35f, 1, 1, .9f });
                _group.alpha = Tweener.Keys(e, at, new[] { 0, 1, 1, 1, 0f });
            }, () => Destroy(gameObject), this);
        }
    }
}
