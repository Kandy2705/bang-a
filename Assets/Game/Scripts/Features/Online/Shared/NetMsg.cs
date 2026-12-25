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
        public const string Start = "start";     // (chỉ chủ phòng) bắt đầu từ phòng chờ, hoặc chơi lại luôn sau khi có người thắng
        public const string Shoot = "shoot";     // target
        public const string Aa = "aa";
        public const string Again = "again";     // về phòng chờ sau khi hết ván (chỉ chủ phòng)
        public const string Leave = "leave";
        public const string Pause = "pause";     // on (true dừng / false chơi tiếp). Server gửi lại cho cả phòng kèm seat (ai bấm)
        public const string Voice = "voice";     // voice (mã của mình trong kênh nói), on (mic đang mở)
        public const string Ping = "ping";
        public const string React = "react";     // người đang xem thả cảm xúc: stage (hình thứ mấy). Server gửi lại cho cả phòng kèm seat (số ghế trong phòng)
        public const string Throw = "throw";     // Bom chuyền tay: target. Server gửi lại cho cả phòng: shooter (người ném), target, ms (bay bao lâu), left, on (bom dội khiên chứ không phải ném)
        public const string Shield = "shield";   // Bom chuyền tay, mở khiên: on (trên máy mình bom đang bay tới mình). Server gửi lại cho cả phòng: seat, ms (mở bao lâu)

        public const string TugHit = "thit";     // Kéo co, vừa bấm: turn (nhịp mấy), ms (lệch nhịp bao nhiêu, âm là sớm). Server gửi lại cho cả phòng: seat, turn, stage (TugGrade)

        public const string Run = "run";          // Đèn xanh đèn đỏ, vừa nhảy hoặc vừa dừng: on, ms (lúc mấy giờ theo đồng hồ của màn). Server gửi lại cho cả phòng: seat, on, left (đang ở đâu, 0 tới 100000), ms (nhảy từ lúc nào)
        public const string PeekPress = "kpress"; // Thò thụt, vừa bấm: turn (lượt mấy), stage (PeekAct), ms (bấm lúc nào, tính từ lúc lượt hiện ra). Server gửi lại cho cả phòng: seat, turn, stage

        // server → client
        public const string Room = "room";       // code, you, host, state, players, settings
        public const string Error = "error";     // msg
        // Chơi theo màn. Số ghế trong tin của từng trò (turn, bang, throw, boom...) là thứ tự trong bàn của màn đó,
        // table cho biết mỗi chỗ trong bàn là người nào trong phòng. Người đã bị loại không có trong table nhưng vẫn nhận đủ mọi tin.
        public const string Begin = "begin";     // round, rounds, game, table, players (theo table), settings, shooter, ms (giới thiệu màn bao lâu rồi mới chơi)
        public const string RoundEnd = "rend";   // round, rounds, game, table, scores (theo table), seat (người bị loại, số ghế trong phòng), rank, next (trò của màn sau, -1 là hết), ms (bao lâu nữa sang màn sau)
        public const string PartyEnd = "pend";   // table, players: những người trụ lại
        public const string Turn = "turn";       // turn, shooter
        public const string Bang = "bang";       // shooter, target, windowMs
        public const string Press = "press";     // seat, ms
        public const string Result = "result";   // turn, scores, seat (người thấp điểm nhất bị loại, -1 nếu chưa hết màn), on (hoà thấp nhất, chơi tiếp)
        public const string Pong = "pong";
        public const string BombRound = "bround"; // turn (vòng), seat (người cầm đầu tiên), ms (bao lâu nữa bom tới tay), left (bao lâu nữa bom nổ, tính từ lúc gửi)
        public const string BombStage = "bstage"; // stage: bom đổi mặt, left
        public const string Stun = "stun";       // seat mở khiên hụt nên choáng, ms (bao lâu)
        public const string Boom = "boom";       // seat bị loại, on (hết màn)
        // Kéo co: tin begin có scores là đội của từng người (0 trái, 1 phải)
        public const string TugStart = "tstart"; // ms: đồng hồ của màn đang ở đâu, từ đây máy khách tự gõ nhịp theo TugConfig
        public const string TugBeat = "tbeat";   // turn (nhịp vừa chốt), left (dây ở đâu, -1000 tới 1000), ms (đồng hồ của màn)
        public const string TugEnd = "tend";     // shooter (đội thắng), seat bị loại
        // Đèn xanh đèn đỏ
        public const string LightStart = "lstart"; // ms: đồng hồ của màn đang ở đâu
        public const string Light = "light";     // stage (LightColor), ms (đổi đèn lúc nào theo đồng hồ của màn)
        public const string LightBack = "lback"; // seat bị đưa về vạch xuất phát
        public const string LightGoal = "lgoal"; // seat tới đích, rank
        public const string LightEnd = "lend";   // seat bị loại
        // Thò thụt
        public const string PeekCue = "kcue";    // turn (lượt mấy), stage (động tác thật), target (nhứ gì), left (bao lâu sau mới làm thật), shooter (hô gì), ms (hô lúc nào so với động tác thật), windowMs (có bao lâu để bấm)
        public const string PeekClose = "kclose"; // turn, scores (mạng còn lại của từng người)
        public const string PeekEnd = "kend";    // seat bị loại
    }

    public static class RoomState
    {
        public const string Lobby = "lobby", Playing = "playing", Over = "over";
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
        public bool lost;           // đã bị loại, đang ngồi xem
    }

    [Serializable]
    public class NetSettings
    {
        public int games = -1;     // các trò được chọn, mỗi trò một bit (PartyGame.Bit); -1 là chọn hết
        public bool speedUp;
        public bool noPenalty;
        public int fillTo = 4;     // bot lấp chỗ cho đủ số người này khi bắt đầu (2–8)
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
        public int left = -1;
        public int turn;
        public int stage;
        public int round, rounds;
        public int game = -1, next = -1;
        public int rank;
        public bool on;
        public string voice = "";   // tin "room": tên kênh nói của phòng; tin "voice": mã người gửi
        public int version;   // server ghi phiên bản giao thức vào pong
        public int[] scores = new int[0];
        public int[] table = new int[0];
        public NetPlayer[] players = new NetPlayer[0];
        public NetSettings settings = new NetSettings();

        public NetMsg() { }
        public NetMsg(string type) { t = type; }
    }

    public static class NetConst
    {
        public const int DefaultPort = 5080;
        /// <summary>Tăng khi gói tin hoặc luật bắn đổi; máy khách thấy server cũ hơn thì bật lại server trên máy.</summary>
        public const int Protocol = 19;
        /// <summary>Màn giới thiệu trò: đủ đọc luật và đếm 3, 2, 1.</summary>
        public const int RoundIntroMs = 4600;
        /// <summary>Xem kết quả màn rồi tự sang màn sau; màn cuối thì ngắn hơn, sang luôn màn người thắng.</summary>
        public const int RoundEndMs = 7000, LastRoundEndMs = 4500;
        /// <summary>Hết màn rồi còn để nguyên bàn chơi chừng này cho mọi người thấy ai bị loại.</summary>
        public const int BangAOverMs = 1600, BoomOverMs = 3000, TugOverMs = 3400, LightOverMs = 3000, PeekOverMs = 3000, Reactions = 4, ReactGapMs = 400;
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
