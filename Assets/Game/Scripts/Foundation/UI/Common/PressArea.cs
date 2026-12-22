using System;
using Game.Foundation.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Foundation.UI.Common
{
    /// <summary>Nhận chạm/chuột. Down phản hồi ngay lúc bấm (dùng cho nút Á và chọn người để bắn).</summary>
    public class PressArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public event Action Down, Up, Click, Enter, Exit;
        /// <summary>Không phát tiếng click (nút Á, chọn người để bắn: đã có tiếng riêng).</summary>
        public bool Quiet;
        public void OnPointerDown(PointerEventData e) => Down?.Invoke();
        public void OnPointerUp(PointerEventData e) => Up?.Invoke();
        public void OnPointerClick(PointerEventData e)
        {
            if (!Quiet && Click != null) SfxService.Instance?.Click();
            Click?.Invoke();
        }
        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
    }
}
