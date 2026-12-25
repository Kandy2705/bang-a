using Game.Features.SunVillage;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Menu Sun Village > Xem màn hình: bấm tên màn để xem trong Game view (không cần Play), bấm "Sửa" để mở prefab kéo tay.
    /// Hàng nút trên cùng đổi khung máy tính / điện thoại. Cửa sổ này không ghi đè prefab nào.
    /// </summary>
    public class SunVillageScreens : EditorWindow
    {
        public const string ScenePath = "Assets/Game/Bundles/Scenes/SunVillage_Preview.unity";
        public const string BombScenePath = "Assets/Game/Bundles/Scenes/BombPass_Demo.unity";
        public const string TugScenePath = "Assets/Game/Bundles/Scenes/TugOfWar_Demo.unity";
        public const string LightScenePath = "Assets/Game/Bundles/Scenes/LightRace_Demo.unity";
        public const string PeekScenePath = "Assets/Game/Bundles/Scenes/Peek_Demo.unity";

        // Cỡ tính theo đơn vị thiết kế, để khung trong Prefab Mode cũng đúng tỉ lệ
        static readonly (string name, uint w, uint h)[] Sizes =
        {
            ("Máy tính", 1920, 1080), ("Điện thoại ngang", 2340, 1080), ("Điện thoại dọc", 1080, 2340), ("Gần vuông", 1920, 1700),
        };

        Vector2 _scroll;

        [MenuItem("Sun Village/Xem màn hình", priority = 0)]
        static void Open() { GetWindow<SunVillageScreens>("Sun Village"); OpenScene(); }

        [MenuItem("Sun Village/Chơi thử Bom chuyền tay", priority = 20)]
        static void PlayBomb() => PlayScene(BombScenePath);

        [MenuItem("Sun Village/Chơi thử Kéo co", priority = 21)]
        static void PlayTug() => PlayScene(TugScenePath);

        [MenuItem("Sun Village/Chơi thử Đèn xanh đèn đỏ", priority = 22)]
        static void PlayLight() => PlayScene(LightScenePath);

        [MenuItem("Sun Village/Chơi thử Thò thụt", priority = 23)]
        static void PlayPeek() => PlayScene(PeekScenePath);

        static void PlayScene(string path)
        {
            if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path);
            EditorApplication.EnterPlaymode();
        }

        static ScreenPreview OpenScene()
        {
            var p = FindAnyObjectByType<ScreenPreview>();
            if (p != null) return p;
            if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            EditorSceneManager.OpenScene(ScenePath);
            return FindAnyObjectByType<ScreenPreview>();
        }

        void OnGUI()
        {
            GUILayout.Label("Khung màn hình", EditorStyles.boldLabel);
            using (new GUILayout.HorizontalScope())
                foreach (var s in Sizes)
                    if (GUILayout.Button(s.name))
                    {
                        PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
                        PlayModeWindow.SetCustomRenderingResolution(s.w, s.h, "SV " + s.name);
                    }

            var preview = FindAnyObjectByType<ScreenPreview>();
            if (preview == null)
            {
                if (GUILayout.Button("Mở scene xem thử", GUILayout.Height(30))) OpenScene();
                return;
            }
            GUILayout.Space(6);
            GUILayout.Label("Bấm tên để xem, bấm Sửa để mở prefab", EditorStyles.boldLabel);
            _scroll = GUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < preview.Screens.Count; i++)
                using (new GUILayout.HorizontalScope())
                {
                    var e = preview.Screens[i];
                    var old = GUI.backgroundColor;
                    if (i == preview.Index) GUI.backgroundColor = new Color(1, .85f, .3f);
                    if (GUILayout.Button(e.Title, GUILayout.Height(24))) Show(preview, i);
                    GUI.backgroundColor = old;
                    if (GUILayout.Button("Sửa", GUILayout.Width(50), GUILayout.Height(24))) AssetDatabase.OpenAsset(e.Prefab);
                }
            GUILayout.EndScrollView();
        }

        static void Show(ScreenPreview p, int i)
        {
            if (StageUtility.GetCurrentStage() != StageUtility.GetMainStage()) StageUtility.GoToMainStage();
            p.Fit();
            p.Show(i);
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
