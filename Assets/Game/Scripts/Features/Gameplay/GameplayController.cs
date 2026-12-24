using System.Collections.Generic;
using Game.Features.Gameplay.Data;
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
    /// Điều khiển phòng chơi: mở màn chơi của trò được chọn, tạm dừng, hiện người thắng, bỏ màn chơi khi xong.
    /// Không biết gì về luật từng trò: mỗi trò là một MiniGameSO và một lớp con của MiniGame.
    /// Phần phòng online nằm ở GameplayController.Online.
    /// </summary>
    public partial class GameplayController : MonoBehaviour
    {
        int Me => _you;   // ghế của bạn, theo số ghế của server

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

        /* ---------- mở, đóng màn chơi ---------- */
        void OpenGame(MiniGameContext ctx)
        {
            _ctx = ctx;
            _loader.Open(ctx, game =>
            {
                if (game == null) { BackToLobby(); _onlineUI.LobbyStatus("<color=#e23b4c>Không mở được trò này</color>"); return; }
                _ui.CloseAll();
                _sfx.PlayMusic(); _sfx.Duck(false);
                game.PauseRequested += TogglePause;
                game.PlayerClicked += OnPlayerRow;
                game.Finished += r => StartCoroutine(MiniGameEnding.Show(_ui, _loader, ctx, r, OnlineAgain, ShowOnline));
                game.Begin(ctx);
                RefreshVoiceBadges();
                while (_early.Count > 0 && Game == game) OnGameMessage(_early.Dequeue());
            });
        }

        /// <summary>Bỏ màn chơi đang mở hoặc đang nạp dở, trả RAM.</summary>
        void CloseGame()
        {
            Time.timeScale = 1;
            _early.Clear();
            _loader.Close();
        }

        /// <summary>Thông báo ngắn trên màn chơi đang mở.</summary>
        void GameToast(string rich, float ms) { if (Game != null) Game.Toast(rich, ms); }

        /* ---------- tạm dừng ---------- */
        public void TogglePause() { if (Game != null && Game.Playing) RequestPause(!Game.Paused); }
        void Resume() => RequestPause(false);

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
