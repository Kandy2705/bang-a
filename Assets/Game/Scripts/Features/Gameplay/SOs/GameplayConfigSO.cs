using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Features.Gameplay
{
    /// <summary>Một nhân vật trong bộ 15 nhân vật: tên, ba tư thế (ngồi, cầm súng, hét Á), ảnh đầu và màu áo.</summary>
    [Serializable]
    public class CharacterData
    {
        public string Id;
        public string Name;
        public Sprite Normal;
        public Sprite Yell;
        [Tooltip("Tư thế cầm súng (chĩa sang phải)")] public Sprite Gun;
        [Header("Tư thế cầm súng tách lớp, để súng xoay theo hướng ngắm (Tools/CharGen/cut_gun_arm.swift)")]
        [Tooltip("Thân, không có súng")] public Sprite AimBody;
        [Tooltip("Súng, xoay quanh AimPivot")] public Sprite AimGun;
        [Tooltip("Cẳng tay, nằm đè lên súng")] public Sprite AimHand;
        [Tooltip("Cổ tay, theo ảnh 512×512, gốc ở góc trên bên trái")] public Vector2 AimPivot;
        [Tooltip("Độ ngước sẵn của súng trong hình")] public float AimAngle;
        [Tooltip("Ảnh đầu: ô chọn nhân vật, danh sách phòng, bảng điểm")] public Sprite Avatar;
        [Tooltip("Tư thế thắng (màn kết thúc)")] public Sprite Win;
        [Tooltip("Màu áo: dùng cho chấm màu ở bảng xếp hạng và pháo giấy")] public Color Shirt = Color.white;
        [Tooltip("Màu tay (tô lên hình tay trắng)")] public Color Hand = Color.white;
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
