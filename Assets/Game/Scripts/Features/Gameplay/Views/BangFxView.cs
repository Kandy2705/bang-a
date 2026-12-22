using Game.Foundation.Tween;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    /// <summary>Chữ BANG! (hình fx_bang_text) kèm vệt chuyển động, đặt cạnh súng và hướng về mục tiêu.</summary>
    public class BangFxView : MonoBehaviour
    {
        [SerializeField] Image _word;
        [SerializeField] Image _lines;
        [SerializeField] CanvasGroup _group;

        /// <summary>s: cỡ nhân vật; dirDeg: hướng bắn (độ, kim đồng hồ, 0 = sang phải).</summary>
        public void Play(float s, float dirDeg = 0)
        {
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(s * 1.13f, s * 1.13f * .625f);
            float rot = Random.Range(-8f, 8f);
            _lines.rectTransform.localEulerAngles = new Vector3(0, 0, -dirDeg);
            Tweener.Run(900, k =>
            {
                float t = k * 900;
                rt.localScale = Vector3.one * (t < 200 ? Tweener.Keys(t / 200, new[] { 0, .6f, 1 }, new[] { .3f, 1.15f, 1f }) : 1);
                _word.rectTransform.localEulerAngles = new Vector3(0, 0, rot);
                _group.alpha = t < 600 ? 1 : 1 - (t - 600) / 300;
            }, () => Destroy(gameObject), this);
        }
    }
}
