using System.IO;
using Game.Features.Online.Voice;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Gắn nút mic vào prefab PlayUI (cạnh nút tạm dừng) và OnlineUI (phòng chờ, cạnh nút quay lại), một lần.
    /// Chỉ thêm đúng nút đó, đã có thì bỏ qua. Bản trước khi gắn được chép vào Backups/TruocNutMic.
    /// Cũng ghi lý do dùng mic cho macOS và iOS nếu còn trống (thiếu thì máy không cho mở mic).
    /// </summary>
    [InitializeOnLoad]
    static class VoiceSetup
    {
        const string PlayPrefab = "Assets/Game/Bundles/UI/PlayUI/Prefabs/PlayUI.prefab";
        const string OnlinePrefab = "Assets/Game/Bundles/UI/OnlineUI/Prefabs/OnlineUI.prefab";

        static VoiceSetup() => EditorApplication.delayCall += Run;

        [MenuItem("Tools/Bang A/Gắn nút mic")]
        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (string.IsNullOrEmpty(PlayerSettings.iOS.microphoneUsageDescription))
                PlayerSettings.iOS.microphoneUsageDescription = "Bằng Á dùng mic để bạn nói chuyện với mọi người trong phòng.";
            Add(PlayPrefab, "Content/PauseButton", -130);
            Add(OnlinePrefab, "Content/LobbyPanel/BackButton", 140);
        }

        static void Add(string path, string besidePath, float dx)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null || Resources.Load<Sprite>("SoundUI/mic_off") == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var beside = root.transform.Find(besidePath) as RectTransform;
                if (beside == null || beside.parent.Find(MicButton.NodeName) != null) return;
                var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Backups", "TruocNutMic");
                Directory.CreateDirectory(dir);
                var copy = Path.Combine(dir, Path.GetFileName(path));
                if (!File.Exists(copy)) File.Copy(path, copy);
                MicButton.Build(beside, dx);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[Bằng Á] Đã gắn nút mic vào " + Path.GetFileNameWithoutExtension(path));
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
