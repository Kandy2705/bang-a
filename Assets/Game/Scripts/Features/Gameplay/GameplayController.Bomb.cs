using System.Collections.Generic;
using System.Linq;
using Game.Features.BombPass;
using Game.Features.Gameplay.UI;
using Game.Features.Online.Shared;
using Game.Foundation.UI;

namespace Game.Features.Gameplay
{
    // Phòng chọn trò Bom chuyền tay: cùng phòng chờ, tạm dừng, nói chuyện với Bằng Á, chỉ khác màn chơi.
    public partial class GameplayController
    {
        BombPassGame _bomb;
        public BombPassGame Bomb => _bomb;

        void BeginBomb()
        {
            EndBomb();
            State = null; Phase = EPhase.None; _paused = false;
            _board.Clear(); _board.gameObject.SetActive(false);
            _sfx.PlayMusic(); _sfx.Duck(false);

            var people = _room.players.Select((p, i) => (p.name, _cast[i])).ToList();
            var ui = _ui.ShowView<BombPassUI>(EAssetUI.BombPassUI);
            ui.PauseRequested -= TogglePause; ui.PauseRequested += TogglePause;
            _bomb = new BombPassGame(ui, _sfx, people, Me, $"phòng {_room?.code}");
            _bomb.ThrowRequested += seat => _net?.Send(new NetMsg(NetType.Throw) { target = seat });
            _bomb.Finished += order => ShowBombResult(people, order);
            RefreshVoiceBadges();
        }

        void ShowBombResult(List<(string, CharacterData)> people, List<int> order)
        {
            EndBomb();
            _sfx.Duck(true); _sfx.Win();
            var result = _ui.ShowView<ResultUI>(EAssetUI.ResultUI);
            BombPassResult.Bind(result, people, order, Me);
            result.AgainRequested -= OnlineAgain; result.AgainRequested += OnlineAgain;
            result.MenuRequested -= ShowOnline; result.MenuRequested += ShowOnline;
        }

        void EndBomb() { _bomb?.Dispose(); _bomb = null; }

        /// <summary>Thông báo ngắn trên màn chơi đang mở.</summary>
        void GameToast(string rich, float ms)
        {
            if (_bomb != null) _bomb.UI.Toast(rich, ms);
            else _playUI?.Toast(rich, ms);
        }
    }
}
