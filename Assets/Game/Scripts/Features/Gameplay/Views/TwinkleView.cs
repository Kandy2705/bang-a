using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    /// <summary>Ngôi sao nhỏ lấp lánh trên sàn.</summary>
    public class TwinkleView : MonoBehaviour
    {
        public float Phase;
        Image _image;

        void Awake() => _image = GetComponent<Image>();

        void Update()
        {
            float k = Mathf.Sin(((Time.time + Phase) / 2.6f) * Mathf.PI * 2) * .5f + .5f;
            _image.color = new Color(1, 1, 1, Mathf.Lerp(.25f, .95f, k));
            transform.localScale = Vector3.one * Mathf.Lerp(.7f, 1.1f, k);
        }
    }
}
