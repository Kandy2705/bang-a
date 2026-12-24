using System.Collections;
using UnityEngine;

namespace Game.Foundation.Assets
{
    /// <summary>
    /// Trả RAM của những hình, tiếng không còn ai dùng. Gọi sau khi huỷ một màn;
    /// nhiều nơi gọi sát nhau thì chỉ dọn một lần.
    /// </summary>
    public class AssetRelease : MonoBehaviour
    {
        const float WaitSeconds = .3f;   // chờ hiệu ứng đóng màn chạy xong

        static AssetRelease _instance;
        float _at = -1;

        public static void Soon()
        {
            if (!Application.isPlaying) return;
            if (_instance == null)
            {
                var go = new GameObject("[AssetRelease]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<AssetRelease>();
            }
            _instance._at = Time.unscaledTime + WaitSeconds;
        }

        IEnumerator Start()
        {
            while (true)
            {
                if (_at >= 0 && Time.unscaledTime >= _at) { _at = -1; yield return Resources.UnloadUnusedAssets(); }
                yield return null;
            }
        }
    }
}
