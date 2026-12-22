using System;
using Game.Foundation.Tween;
using Game.Foundation.UI.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Một ô chọn nhân vật ở phòng chờ: khung ô, ảnh đầu, dấu tích khi chọn, lớp tối khi người khác đã lấy.</summary>
    public class CharacterItemView : MonoBehaviour
    {
        [SerializeField] Image _slot;
        [SerializeField] Image _face;
        [SerializeField] GameObject _check;
        [SerializeField] GameObject _takenCover;
        [SerializeField] PressArea _press;
        [SerializeField] Sprite _normal;
        [SerializeField] Sprite _selected;

        public event Action Clicked;
        bool _on, _taken;

        void Awake() => _press.Click += () => { if (!_taken) Clicked?.Invoke(); };

        public void Bind(CharacterData c) => _face.sprite = c.Avatar != null ? c.Avatar : c.Normal;

        public void Select(bool on)
        {
            _slot.sprite = on ? _selected : _normal;
            _check.SetActive(on);
            if (on && !_on) Tweener.Run(220, k => transform.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .5f, 1 }, new[] { 1, 1.08f, 1f }), () => transform.localScale = Vector3.one, this);
            _on = on;
        }

        /// <summary>Người khác đã lấy nhân vật này: phủ tối, không bấm được.</summary>
        public void SetTaken(bool taken) { _taken = taken; _takenCover.SetActive(taken); }
    }
}
