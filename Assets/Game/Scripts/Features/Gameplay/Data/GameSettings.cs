using UnityEngine;

namespace Game.Features.Gameplay.Data
{
    /// <summary>Lựa chọn của người chơi trên máy này, lưu bằng PlayerPrefs.</summary>
    public class GameSettings
    {
        public string PlayerName = "";
        public int People = 5;          // 2..8, thiếu người thì thêm bot
        public int Games = -1;          // các trò được chọn, mỗi trò một bit; -1 là chọn hết
        public int Rounds = 3;          // số màn, mỗi màn loại một người
        public int LevelIndex = 1;      // 0 Chậm, 1 Vừa, 2 Nhanh
        public int CharacterIndex;     // nhân vật của bạn trong bộ 15
        public bool SpeedUp;
        public bool NoPenalty;
        public string ServerAddress = "localhost";  // máy chạy server Bằng Á (chơi online)
        public bool DoNotSave;

        const string K = "banga.";

        public static GameSettings Load() => new GameSettings
        {
            PlayerName = PlayerPrefs.GetString(K + "name", ""),
            People = Mathf.Clamp(PlayerPrefs.GetInt(K + "people", 5), 2, 8),
            Games = PlayerPrefs.GetInt(K + "games", -1),
            Rounds = Mathf.Max(1, PlayerPrefs.GetInt(K + "rounds", 3)),
            LevelIndex = Mathf.Clamp(PlayerPrefs.GetInt(K + "level", 1), 0, 2),
            CharacterIndex = Mathf.Max(0, PlayerPrefs.GetInt(K + "character", 0)),
            SpeedUp = PlayerPrefs.GetInt(K + "speedUp", 0) == 1,
            NoPenalty = PlayerPrefs.GetInt(K + "noPenalty", 0) == 1,
            ServerAddress = PlayerPrefs.GetString(K + "server", "localhost"),
        };

        public void Save()
        {
            if (DoNotSave) return;
            PlayerPrefs.SetString(K + "name", PlayerName);
            PlayerPrefs.SetInt(K + "people", People);
            PlayerPrefs.SetInt(K + "games", Games);
            PlayerPrefs.SetInt(K + "rounds", Rounds);
            PlayerPrefs.SetInt(K + "level", LevelIndex);
            PlayerPrefs.SetInt(K + "character", CharacterIndex);
            PlayerPrefs.SetInt(K + "speedUp", SpeedUp ? 1 : 0);
            PlayerPrefs.SetInt(K + "noPenalty", NoPenalty ? 1 : 0);
            PlayerPrefs.SetString(K + "server", ServerAddress ?? "");
            PlayerPrefs.Save();
        }
    }
}
