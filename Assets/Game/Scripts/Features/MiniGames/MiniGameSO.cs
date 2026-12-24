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
        [Tooltip("Số của trò, khớp với NetGame bên server. Đặt rồi thì đừng đổi")] public int Id;
        public string Title = "";
        [Tooltip("Có tính điểm: phòng chờ hiện hàng \"Chơi tới\", bảng xếp hạng hiện điểm")] public bool HasScore;
        [Tooltip("Dòng chữ dưới người thắng, {0} là số điểm cần đạt")] public string WinSubtitle = "";
        [Tooltip("Trang Cách chơi trong hộp tạm dừng")] [TextArea(6, 14)] public string Help = "";
        [Header("Chỉ nạp khi chơi")]
        [Tooltip("Prefab màn chơi, nằm trong một thư mục Resources, có gắn lớp con của MiniGame")]
        [SerializeField, ResourcePath(typeof(GameObject))] string _screen = "";

        public string ScreenPath => _screen;
#if UNITY_EDITOR
        public void SetScreen(string path) => _screen = path;
#endif
    }
}
