using Game.Features.Gameplay.UI;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Gắn hàng nút Âm thanh / Nhạc nền vào prefab PauseUI (Content/SoundToggles), một lần.
    /// Chỉ thêm đúng nhánh đó, không đụng phần còn lại của prefab. Đã có rồi thì bỏ qua.
    /// </summary>
    [InitializeOnLoad]
    static class PauseSoundToggles
    {
        const string PrefabPath = "Assets/Game/Bundles/UI/PauseUI/Prefabs/PauseUI.prefab";

        static PauseSoundToggles() => EditorApplication.delayCall += () => Add(false);

        [MenuItem("Tools/Bang A/Gắn nút âm thanh vào Pause")]
        static void Menu() => Add(true);

        static void Add(bool fromMenu)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return;
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var content = root.transform.Find("Content") as RectTransform;
                if (content == null) return;
                if (content.Find("SoundToggles") != null) { if (fromMenu) Debug.Log("[Bằng Á] PauseUI đã có nút âm thanh."); return; }
                var exit = content.Find("ExitButton") as RectTransform;
                Vector2 pos; float size;
                if (exit == null || !SoundToggles.FitBelow(content, exit, out pos, out size)) { pos = new Vector2(0, content.rect.yMin + 95); size = 130; }
                SoundToggles.BuildRow(content, pos, size);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[Bằng Á] Đã gắn nút Âm thanh / Nhạc nền vào PauseUI (Content/SoundToggles).");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
