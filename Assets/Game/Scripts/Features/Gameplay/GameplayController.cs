using System.Collections.Generic;
using Game.Features.Gameplay.Data;
using Game.Features.Gameplay.UI;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Features.Online.Voice;
using Game.Foundation.Audio;
using Game.Foundation.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Features.Gameplay
{
    /// <summary>
    /// Điều khiển phòng chơi: giữ màn chơi đang mở, tạm dừng. Thứ tự các màn nằm ở GameplayController.Party.
    /// Không biết gì về luật từng trò: mỗi trò là một MiniGameSO và một lớp con của MiniGame.
    /// Phần phòng online nằm ở GameplayController.Online.
    /// </summary>
    public partial class GameplayController : MonoBehaviour
    {
        UIManager _ui;
        MiniGameLoader _loader;
        MiniGameCatalogSO _games;
        SfxService _sfx;
        GameplayConfigSO _config;
        GameSettings _settings;

        MiniGameContext _ctx;
        readonly Queue<NetMsg> _early = new Queue<NetMsg>();   // tin tới trong lúc màn chơi đang được nạp

        /// <summary>Màn chơi đang mở, null khi ở ngoài phòng chờ hoặc đang nạp.</summary>
        public MiniGame Game => _loader?.Current;
        public bool Loading => _loader != null && _loader.Loading;

        public void Construct(UIManager ui, MiniGameLoader loader, MiniGameCatalogSO games, SfxService sfx, GameplayConfigSO config, GameSettings settings)
        {
            _ui = ui; _loader = loader; _games = games; _sfx = sfx; _config = config; _settings = settings;
            BindVoice();
        }

        static string Esc(string s) => MiniGameContext.Esc(s);

        /* ---------- đóng màn chơi ---------- */
        /// <summary>Bỏ màn chơi đang mở hoặc đang nạp dở, trả RAM.</summary>
        void CloseGame()
        {
            Time.timeScale = 1;
            StopFlow();
            _begun = false; _early.Clear();
            _loader.Close();
        }

        /// <summary>Thông báo ngắn trên màn chơi đang mở.</summary>
        void GameToast(string rich, float ms) { if (Game != null) Game.Toast(rich, ms); }

        /* ---------- tạm dừng ---------- */
        public void TogglePause()
        {
            if (Game == null || !_begun || !Game.Playing) return;
            if (!_ctx.Watching) RequestPause(!Game.Paused);
            else if (_ui.Find(EAssetUI.PauseUI) is PauseUI p && p.IsOpen) Resume();
            else ShowPause("Bạn đang xem, ván vẫn chạy tiếp");   // người xem chỉ mở bảng cho riêng mình
        }

        void Resume()
        {
            if (_ctx == null || !_ctx.Watching) RequestPause(false);
            else if (Game == null || !Game.Paused) _ui.Close(EAssetUI.PauseUI);   // cả phòng đang dừng thì đợi người chơi bấm tiếp
        }

        void ShowPause(string who)
        {
            var pause = _ui.ShowView<PauseUI>(EAssetUI.PauseUI);
            pause.ResumeRequested -= Resume; pause.ResumeRequested += Resume;
            pause.MenuRequested -= LeaveToLobby; pause.MenuRequested += LeaveToLobby;
            pause.ExitRequested -= ExitRoom; pause.ExitRequested += ExitRoom;
            pause.SetHelp(_ctx.Info.Help);
            pause.SetWho(who);
        }

        static bool PauseKey()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        void Update()
        {
            _net?.Pump();
            SfxService.VoiceActive = VoiceChat.OthersSpeaking;
            if (PauseKey()) TogglePause();
        }
    }
}
