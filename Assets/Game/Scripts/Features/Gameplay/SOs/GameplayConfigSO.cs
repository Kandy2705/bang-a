using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Features.Gameplay
{
    /// <summary>
    /// Một nhân vật trong bộ 15 nhân vật: tên, ảnh đầu, màu áo. Phần này nhẹ nên luôn có sẵn cho phòng chờ.
    /// Hình cả người (Poses) chỉ có trong lúc nhân vật đang ngồi trong ván, MiniGameLoader nạp vào và bỏ ra.
    /// </summary>
    [Serializable]
    public class CharacterData
    {
        [Tooltip("Cũng là tên file hình trong Resources/Characters")] public string Id;
        public string Name;
        [Tooltip("Ảnh đầu: ô chọn nhân vật, danh sách phòng, bảng điểm")] public Sprite Avatar;
        [Tooltip("Màu áo: dùng cho chấm màu ở bảng xếp hạng và pháo giấy")] public Color Shirt = Color.white;
        [Tooltip("Màu tay (tô lên hình tay trắng)")] public Color Hand = Color.white;

        [NonSerialized] public CharacterPosesSO Poses;
        /// <summary>Hình cầm súng, chỉ có khi đang chơi Bằng Á.</summary>
        [NonSerialized] public BangA.GunPosesSO Guns;

        public Sprite Normal => Poses != null ? Poses.Normal : Avatar;
        public Sprite Yell => Poses != null && Poses.Yell != null ? Poses.Yell : Normal;

        public void Unload() { Poses = null; Guns = null; }
    }

    /// <summary>Cấu hình ván chơi: bộ nhân vật và các mốc điểm thắng.</summary>
    [CreateAssetMenu(menuName = "Game/Gameplay/Gameplay Config", fileName = "GameplayConfig")]
    public class GameplayConfigSO : ScriptableObject
    {
        public List<CharacterData> Characters = new List<CharacterData>();
        public int[] WinScoreOptions = { 15, 10, 5 };

        public CharacterData Character(int i) => Characters.Count == 0 ? null : Characters[Mathf.Clamp(i, 0, Characters.Count - 1)];

        /// <summary>Chọn nhân vật cho ván: ghế 0 là bạn, các bot lấy ngẫu nhiên những nhân vật còn lại, không trùng nhau.</summary>
        public List<CharacterData> PickCast(int mine, int bots, System.Random rnd)
        {
            var me = Character(mine);
            var pool = new List<CharacterData>(Characters);
            pool.Remove(me);
            for (int i = pool.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
            var cast = new List<CharacterData> { me };
            for (int i = 0; i < bots; i++) cast.Add(pool[i % Math.Max(1, pool.Count)]);
            return cast;
        }

        public static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    }
}
