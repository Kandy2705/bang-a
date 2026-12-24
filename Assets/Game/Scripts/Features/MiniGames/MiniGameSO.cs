using Game.Foundation.Assets;
using UnityEngine;

namespace Game.Features.MiniGames
{
    /// <summary>
    /// Một trò chơi trong Sun Village: mỗi trò một file (Bundles/Config/MiniGames).
    /// File này nhẹ nên luôn nạp sẵn để phòng chờ liệt kê trò. Hình, tiếng, màn chơi nằm hết trong prefab ở ô "Màn chơi",
    /// chỉ vào RAM khi ván bắt đầu và bị bỏ đi khi thôi chơi.
    /// Thêm trò mới: tạo file này, làm prefab có gắn một lớp con của MiniGame, rồi thêm file vào MiniGameCatalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Mini Game/Trò chơi", fileName = "MiniGame")]
    public class MiniGameSO : ScriptableObject
    {
        [Tooltip("Số của trò, khớp với PartyGames bên server. Đặt rồi thì đừng đổi")] public int Id;
        public string Title = "";
        [Header("Số người chơi được")]
        [Tooltip("Ít người hơn thì màn Luật chơi khoá trò này. Đổi số thì đổi cả GameConfig / BombConfig bên luật")] [Range(2, 8)] public int MinPlayers = 2;
        [Range(2, 8)] public int MaxPlayers = 8;
        [Header("Chữ")]
        [Tooltip("Luật thật ngắn, trên thẻ trò ở màn Luật chơi")] public string ShortRule = "";
        [Tooltip("Luật một dòng ở màn giới thiệu trước khi chơi")] public string IntroRule = "";
        [Tooltip("Vì sao bị loại, ở màn kết quả")] public string OutReason = "";
        [Tooltip("Vì sao bị loại, nói với chính người đó")] public string OutReasonMe = "";
        [Tooltip("Trang Cách chơi trong hộp tạm dừng")] [TextArea(6, 14)] public string Help = "";
        [Header("Chỉ nạp khi chơi")]
        [Tooltip("Prefab màn chơi, nằm trong một thư mục Resources, có gắn lớp con của MiniGame")]
        [SerializeField, ResourcePath(typeof(GameObject))] string _screen = "";

        [Tooltip("Hình trên thẻ trò và màn giới thiệu, nằm trong một thư mục Resources")]
        [SerializeField, ResourcePath(typeof(Sprite))] string _icon = "";

        public string ScreenPath => _screen;
        public Sprite LoadIcon() => string.IsNullOrEmpty(_icon) ? null : Resources.Load<Sprite>(_icon);
#if UNITY_EDITOR
        public void SetPaths(string screen, string icon) { _screen = screen; _icon = icon; }
#endif
    }
}
