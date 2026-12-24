using Game.Features.Gameplay;
using Game.Features.Gameplay.Data;
using Game.Features.MiniGames;
using Game.Foundation.Audio;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using UnityEngine;

namespace Game.App
{
    /// <summary>
    /// Điểm khởi động của scene Gameplay: tạo các dịch vụ và nối chúng vào nhau
    /// (giống vai trò GlobalScope/GameplayScope của Solitaire, nhưng nối tay vì project chưa có VContainer).
    /// </summary>
    public class GameEntry : MonoBehaviour
    {
        [SerializeField] UIAssetsSO _uiAssets;
        [SerializeField] AudioConfigSO _audioConfig;
        [SerializeField] GameplayConfigSO _gameplayConfig;
        [SerializeField] MiniGameCatalogSO _miniGames;
        [SerializeField] RectTransform _uiRoot;
        [SerializeField] SfxService _sfx;
        [SerializeField] GameplayController _gameplay;
        [SerializeField] bool _autoStart = true;

        public GameplayController Gameplay => _gameplay;
        public GameSettings Settings { get; private set; }

        void Awake()
        {
            Application.targetFrameRate = 60;
#if UNITY_EDITOR || UNITY_STANDALONE
            Application.runInBackground = true;   // bấm sang cửa sổ khác vẫn giữ kết nối phòng và nghe được tiếng nói
#endif
            AutoWire();
            if (_uiAssets == null || _audioConfig == null || _gameplayConfig == null || _miniGames == null || _uiRoot == null || _sfx == null || _gameplay == null)
            {
                Debug.LogError("[Bằng Á] GameEntry chưa được gán đủ. Hãy chạy menu Bằng Á > Dựng lại toàn bộ rồi mở scene Assets/Game/Bundles/Scenes/Gameplay.unity.");
                enabled = false;
                return;
            }
            CanvasFit.Ensure(_uiRoot);
            Settings = GameSettings.Load();
            _sfx.Construct(_audioConfig);
            _gameplay.Construct(new UIManager(_uiAssets, _uiRoot), new MiniGameLoader(_gameplay, _uiRoot), _miniGames, _sfx, _gameplayConfig, Settings);
        }

        /// <summary>
        /// Tự bổ sung những tham chiếu còn trống: trong Editor nạp cấu hình mặc định ở Bundles/Config,
        /// và tìm UIRoot, Sfx, Gameplay trong scene. Ghi cảnh báo để biết scene cần được dựng lại.
        /// </summary>
        void AutoWire()
        {
#if UNITY_EDITOR
            T Load<T>(string path, T current) where T : Object
            {
                if (current != null) return current;
                var a = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (a != null) Debug.LogWarning($"[Bằng Á] GameEntry chưa gán {typeof(T).Name}, đã tự nạp {path}. Chạy menu Bằng Á > Dựng lại toàn bộ để gán hẳn.");
                return a;
            }
            _uiAssets = Load(UIAssetsPath, _uiAssets);
            _audioConfig = Load(AudioConfigPath, _audioConfig);
            _gameplayConfig = Load(GameplayConfigPath, _gameplayConfig);
            _miniGames = Load(MiniGamesPath, _miniGames);
#endif
            if (_sfx == null) _sfx = FindAnyObjectByType<SfxService>();
            if (_gameplay == null) _gameplay = FindAnyObjectByType<GameplayController>();
            if (_uiRoot == null)
            {
                var go = GameObject.Find("UIRoot");
                if (go != null) _uiRoot = go.transform as RectTransform;
            }
        }

        const string UIAssetsPath = "Assets/Game/Bundles/Config/UI/UIAssets.asset";
        const string AudioConfigPath = "Assets/Game/Bundles/Config/Audio/AudioConfig.asset";
        const string GameplayConfigPath = "Assets/Game/Bundles/Config/Gameplay/GameplayConfig.asset";
        const string MiniGamesPath = "Assets/Game/Bundles/Config/MiniGames/MiniGameCatalog.asset";

        void Start() { if (enabled && _autoStart) _gameplay.ShowOnline(); }
    }
}
