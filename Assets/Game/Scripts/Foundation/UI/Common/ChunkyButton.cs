using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Foundation.UI.Common
{
    /// <summary>Nút to viền dày, lún xuống 6px và co 0.96 khi bấm (prefab UI/Common/Prefabs/Elements/Button).</summary>
    public class ChunkyButton : MonoBehaviour
    {
        [SerializeField] RectTransform _face;
        [SerializeField] Image _fill;
        [SerializeField] TMP_Text _label;
        [SerializeField] PressArea _press;
        [SerializeField] Image _icon;
        [SerializeField] float _sink = 6f;

        public event Action Clicked;
        public TMP_Text Label => _label;
        public Image Icon => _icon;

        void Awake()
        {
            _press.Down += () => { _face.anchoredPosition = new Vector2(0, -_sink); _face.localScale = Vector3.one * .96f; };
            _press.Up += () => { _face.anchoredPosition = Vector2.zero; _face.localScale = Vector3.one; };
            _press.Click += () => Clicked?.Invoke();
        }

        public void SetText(string s) { if (_label != null) _label.text = s; }
        public void SetFill(Color c) => _fill.color = c;

        /// <summary>Đổi nền (vd. chip tím ↔ vàng khi được chọn) và màu chữ.</summary>
        public void SetStyle(Sprite fill, Color label)
        {
            if (fill != null) _fill.sprite = fill;
            _fill.color = Color.white;
            if (_label != null) _label.color = label;
        }
    }
}
