using UnityEngine;

namespace Game.Features.Gameplay.Data
{
    /// <summary>Lựa chọn ở màn hình chọn bot, lưu bằng PlayerPrefs.</summary>
    public class GameSettings
    {
        public string PlayerName = "";
        public int BotCount = 4;        // 3..7 (bàn tối thiểu 4 người)
        public int Game;                // NetGame: 0 Bằng Á, 1 Bom chuyền tay
        public int LevelIndex = 1;      // 0 Chậm, 1 Vừa, 2 Nhanh
        public int WinScore = 15;
        public int CharacterIndex;     // nhân vật của bạn trong bộ 15
        public bool SpeedUp;
        public bool NoPenalty;
        public string ServerAddress = "localhost";  // máy chạy server Bằng Á (chơi online)
        public bool DoNotSave;

        const string K = "banga.";

        public static GameSettings Load() => new GameSettings
        {
            PlayerName = PlayerPrefs.GetString(K + "name", ""),
            BotCount = Mathf.Clamp(PlayerPrefs.GetInt(K + "bots", 4), 3, 7),
            Game = PlayerPrefs.GetInt(K + "game", 0),
            LevelIndex = Mathf.Clamp(PlayerPrefs.GetInt(K + "level", 1), 0, 2),
            WinScore = PlayerPrefs.GetInt(K + "win", 15),
            CharacterIndex = Mathf.Max(0, PlayerPrefs.GetInt(K + "character", 0)),
            SpeedUp = PlayerPrefs.GetInt(K + "speedUp", 0) == 1,
            NoPenalty = PlayerPrefs.GetInt(K + "noPenalty", 0) == 1,
            ServerAddress = PlayerPrefs.GetString(K + "server", "localhost"),
        };

        public void Save()
        {
            if (DoNotSave) return;
            PlayerPrefs.SetString(K + "name", PlayerName);
            PlayerPrefs.SetInt(K + "bots", BotCount);
            PlayerPrefs.SetInt(K + "game", Game);
            PlayerPrefs.SetInt(K + "level", LevelIndex);
            PlayerPrefs.SetInt(K + "win", WinScore);
            PlayerPrefs.SetInt(K + "character", CharacterIndex);
            PlayerPrefs.SetInt(K + "speedUp", SpeedUp ? 1 : 0);
            PlayerPrefs.SetInt(K + "noPenalty", NoPenalty ? 1 : 0);
            PlayerPrefs.SetString(K + "server", ServerAddress ?? "");
            PlayerPrefs.Save();
        }
    }
}
