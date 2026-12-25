namespace Game.Foundation.UI
{
    /// <summary>Danh sách màn hình dùng chung. Mỗi id ứng với một dòng trong UIAssets.asset.
    /// Giữ số cố định vì UIAssets.asset lưu id dạng số. Màn chơi của từng trò nằm ở MiniGameSO, không thêm vào đây.</summary>
    public enum EAssetUI
    {
        PauseUI = 2,
        OnlineUI = 4,
        RulesUI = 5,
        RoundIntroUI = 6,
        RoundResultUI = 7,
        EliminatedUI = 8,
        WinnerUI = 9,
        SurvivorsUI = 10,
        ConnectionLostUI = 11,
        LeaveRoomUI = 12,
        NoticeUI = 13,
        ReactionUI = 14,
    }
}
