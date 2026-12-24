namespace Game.Foundation.UI
{
    /// <summary>Danh sách màn hình dùng chung. Mỗi id ứng với một dòng trong UIAssets.asset.
    /// Giữ số cố định vì UIAssets.asset lưu id dạng số. Màn chơi của từng trò nằm ở MiniGameSO, không thêm vào đây.</summary>
    public enum EAssetUI
    {
        PauseUI = 2,
        ResultUI = 3,
        OnlineUI = 4,
    }
}
