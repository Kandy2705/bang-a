using System.Collections.Generic;
using UnityEngine;

namespace Game.Features.MiniGames
{
    /// <summary>Danh sách trò đang có, theo thứ tự hiện ở phòng chờ. Chỉ giữ các file MiniGameSO nhẹ, không giữ màn chơi.</summary>
    [CreateAssetMenu(menuName = "Game/Mini Game/Danh sách trò", fileName = "MiniGameCatalog")]
    public class MiniGameCatalogSO : ScriptableObject
    {
        public List<MiniGameSO> Games = new List<MiniGameSO>();

        public MiniGameSO Find(int id) => Games.Find(g => g != null && g.Id == id);
    }
}
