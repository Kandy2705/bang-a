using Game.Features.Online;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Features.MiniGames
{
    /// <summary>
    /// Cách điều khiển của máy này: điện thoại, máy tính bảng thì hiện nút bấm trên màn hình, máy tính thì dùng phím.
    /// Muốn xem giao diện điện thoại ngay trong Unity: đổi khung Game sang Simulator.
    /// </summary>
    public static class Controls
    {
        /// <summary>Ép kiểu điều khiển (kiểm tra tự động dùng). null: tự nhận biết.</summary>
        public static bool? ForceTouch;

        static bool _touched;

        public static bool Touch
        {
            get
            {
                if (ForceTouch.HasValue) return ForceTouch.Value;
                // có người chạm thật vào màn hình thì chắc chắn cần nút, dù máy tự nhận là gì
                if (!_touched && Tapped()) _touched = true;
                return _touched || UnityEngine.Device.Application.isMobilePlatform || WebHost.IsTouch;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { ForceTouch = null; _touched = false; }

#if ENABLE_INPUT_SYSTEM
        static bool Tapped() => Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;

        /// <summary>Phím bên trái: A, ← hoặc phím có dấu &lt;.</summary>
        public static bool LeftPressed
        {
            get { var k = Keyboard.current; return k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.commaKey.wasPressedThisFrame); }
        }
        /// <summary>Phím bên phải: D, → hoặc phím có dấu &gt;.</summary>
        public static bool RightPressed
        {
            get { var k = Keyboard.current; return k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.periodKey.wasPressedThisFrame); }
        }
        public static bool SpacePressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        static bool Tapped() => Input.touchCount > 0;
        public static bool LeftPressed => Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Comma);
        public static bool RightPressed => Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Period);
        public static bool SpacePressed => Input.GetKeyDown(KeyCode.Space);
#endif
    }
}
