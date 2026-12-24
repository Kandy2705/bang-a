using System.Threading.Tasks;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Game.Features.Online
{
    /// <summary>
    /// Những chỗ bản chạy trên trình duyệt khác bản máy tính. Địa chỉ server lấy từ file config.js cạnh trang web
    /// (CI ghi lúc đưa lên), người chơi không phải nhập. Hàm JavaScript nằm ở Plugins/WebGL/BangA.jslib.
    /// </summary>
    public static class WebHost
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool IsWeb = true;
        [DllImport("__Internal")] static extern string BangA_ServerUrl();
        [DllImport("__Internal")] static extern void BangA_Copy(string s);
        [DllImport("__Internal")] static extern void BangA_CheckUpdate();
        [DllImport("__Internal")] static extern int BangA_ReloadForUpdate();

        [DllImport("__Internal")] static extern int BangA_IsTouch();
        /// <summary>Trang web đang mở trên máy dùng ngón tay.</summary>
        public static readonly bool IsTouch = BangA_IsTouch() == 1;

        [DllImport("__Internal")] static extern void BangA_FixVivox();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Init() => BangA_FixVivox();

        [DllImport("__Internal")] static extern void BangA_Mic(int on);
        [DllImport("__Internal")] static extern int BangA_MicState();
        [DllImport("__Internal")] static extern float BangA_MicLevel();

        /// <summary>Xin và mở mic của trình duyệt. False nếu người chơi không cho.</summary>
        public static async Task<bool> OpenMic()
        {
            BangA_Mic(1);
            while (BangA_MicState() == 1) await Awaitable.NextFrameAsync();
            return BangA_MicState() == 2;
        }
        public static void CloseMic() => BangA_Mic(0);
        public static float MicLevel => BangA_MicLevel();

        public static string ServerUrl => BangA_ServerUrl();
        public static void Copy(string s) => BangA_Copy(s);
        /// <summary>Gọi khi về màn chính: có bản mới thì trang tự nạp lại.</summary>
        public static void CheckUpdate() => BangA_CheckUpdate();
        /// <summary>Server khác phiên bản: nạp lại trang. False nếu vừa nạp lại mà vẫn lệch.</summary>
        public static bool ReloadForUpdate() => BangA_ReloadForUpdate() == 1;
#else
        public const bool IsWeb = false;
        public const bool IsTouch = false;
        public static string ServerUrl => "";
        public static void Copy(string s) => GUIUtility.systemCopyBuffer = s;
        public static void CheckUpdate() { }
        public static bool ReloadForUpdate() => false;
#endif

        /// <summary>Chờ theo giờ thật. Trên web không dùng được Task.Delay (cần luồng nền).</summary>
        public static async Task Wait(int ms)
        {
            if (!IsWeb) { await Task.Delay(ms); return; }
            float until = Time.realtimeSinceStartup + ms / 1000f;
            while (Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
        }
    }
}
