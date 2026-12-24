namespace Game.Foundation.UI
{
    /// <summary>Danh sách màn hình. Mỗi id ứng với một prefab trong UIAssets.asset.
    /// Giữ số cố định vì UIAssets.asset lưu id dạng số (số 0 là màn chơi với bot cũ, đã bỏ).</summary>
    public enum EAssetUI
    {
        PlayUI = 1,
        PauseUI = 2,
        ResultUI = 3,
        OnlineUI = 4,
        BombPassUI = 5,
    }
}
