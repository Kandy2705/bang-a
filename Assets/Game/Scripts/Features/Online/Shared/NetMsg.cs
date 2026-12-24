// Gói tin giữa Unity và server (JSON qua WebSocket). Dùng chung cho cả hai bên:
// Unity đọc/ghi bằng JsonUtility, server bằng System.Text.Json (IncludeFields).
// Mọi gói tin có trường t cho biết loại; các trường khác chỉ dùng khi loại đó cần.
using System;

namespace Game.Features.Online.Shared
{
    public static class NetType
    {
        // client → server
        public const string Create = "create";   // name, character, settings
        public const string Join = "join";       // code, name, character
        public const string Pick = "pick";       // character
        public const string Settings = "settings"; // settings (chỉ chủ phòng)
        public const string Start = "start";     // (chỉ chủ phòng)
        public const string Shoot = "shoot";     // target
        public const string Aa = "aa";
        public const string Again = "again";     // về phòng chờ sau khi hết ván (chỉ chủ phòng)
        public const string Leave = "leave";
        public const string Pause = "pause";     // on (true dừng / false chơi tiếp). Server gửi lại cho cả phòng kèm seat (ai bấm)
        public const string Voice = "voice";     // voice (mã của mình trong kênh nói), on (mic đang mở)
        public const string Ping = "ping";
        public const string Throw = "throw";     // Bom chuyền tay: target. Server gửi lại cho cả phòng: shooter (người ném), target, ms (bay bao lâu)

        // server → client
        public const string Room = "room";       // code, you, host, state, players, settings
        public const string Error = "error";     // msg
        public const string Begin = "begin";     // players, settings, shooter: ván bắt đầu
        public const string Turn = "turn";       // turn, shooter
        public const string Bang = "bang";       // shooter, target, windowMs
        public const string Press = "press";     // seat, ms
        public const string Result = "result";   // turn, scores, winner
        public const string Pong = "pong";
        public const string BombRound = "bround"; // turn (vòng), seat (người cầm đầu tiên), ms (bao lâu nữa bom tới tay)
        public const string BombStage = "bstage"; // stage: bom đổi mặt
        public const string Boom = "boom";       // seat bị loại, winner (-1 nếu chưa hết ván)
    }

    public static class RoomState
    {
        public const string Lobby = "lobby", Playing = "playing", Over = "over";
    }

    /// <summary>Số của từng trò (NetSettings.game), khớp với MiniGameSO.Id bên Unity. Tên hiện trong game lấy ở MiniGameSO.</summary>
    public static class NetGame
    {
        public const int BangA = 0, BombPass = 1;
        public static readonly string[] Names = { "Bằng Á", "Bom chuyền tay" };
    }

    [Serializable]
    public class NetPlayer
    {
        public string name = "";
        public int character;
        public bool bot;
        public bool connected = true;
        public string voice = "";   // mã trong kênh nói, rỗng nếu là bot hoặc chưa vào kênh
        public bool mic;            // đang mở mic
    }

    [Serializable]
    public class NetSettings
    {
        public int game;           // NetGame
        public int winScore = 15;
        public bool speedUp;
        public bool noPenalty;
        public int level = 1;      // 0 Chậm, 1 Vừa, 2 Nhanh (cho bot)
        public int fillTo = 4;     // bot lấp chỗ cho đủ số người này khi bắt đầu (4–8)
    }

    [Serializable]
    public class NetMsg
    {
        public string t = "";
        public string code = "";
        public string name = "";
        public string msg = "";
        public string state = "";
        public int character;
        public int you = -1;
        public int host = -1;
        public int seat = -1;
        public int target = -1;
        public int shooter = -1;
        public int ms;
        public int windowMs;
        public int turn;
        public int stage;
        public int winner = -1;
        public bool on;
        public string voice = "";   // tin "room": tên kênh nói của phòng; tin "voice": mã người gửi
        public int version;   // server ghi phiên bản giao thức vào pong
        public int[] scores = new int[0];
        public NetPlayer[] players = new NetPlayer[0];
        public NetSettings settings = new NetSettings();

        public NetMsg() { }
        public NetMsg(string type) { t = type; }
    }

    public static class NetConst
    {
        public const int DefaultPort = 5080;
        /// <summary>Tăng khi gói tin hoặc luật bắn đổi; máy khách thấy server cũ hơn thì bật lại server trên máy.</summary>
        public const int Protocol = 11;
        public const int MaxPlayers = 8, MinPlayers = 4;
        /// <summary>Thời gian màn chọn người bắn đầu (súng nhảy qua các ghế), giống bản bot.</summary>
        public static int IntroMs(int players, int firstShooter) => (players + firstShooter + 1) * 110 + 1400;
        /// <summary>Thời gian hiện +1 / −1 và chuyền súng trước khi sang lượt mới. Người bắn được mấy điểm thì hiện bấy nhiêu chữ +1, mỗi chữ 0,26 giây.</summary>
        public static int ResultMs(int shooterGain) => 2450 + 260 * shooterGain;
        /// <summary>Cho phép tiếng Á tới trễ một chút vì đường truyền.</summary>
        public const int GraceMs = 250;
        /// <summary>Tên 15 nhân vật, cùng thứ tự với GameplayConfig.Characters (server đặt tên bot theo đây).</summary>
        public static readonly string[] CharacterNames =
            { "Bi", "Thỏ", "Cáo", "Vịt", "Mèo", "Gấu", "Gấu Trúc", "Heo", "Ếch", "Cún", "Chuột", "Cánh Cụt", "Khỉ", "Hổ", "Koala" };
    }
}
