using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Foundation.UI.Common
{
    /// <summary>Nhận chạm/chuột. Down phản hồi ngay lúc bấm (dùng cho nút Á và chọn người để bắn).</summary>
    public class PressArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public event Action Down, Up, Click, Enter, Exit;
        public void OnPointerDown(PointerEventData e) => Down?.Invoke();
        public void OnPointerUp(PointerEventData e) => Up?.Invoke();
        public void OnPointerClick(PointerEventData e) => Click?.Invoke();
        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
    }
}
