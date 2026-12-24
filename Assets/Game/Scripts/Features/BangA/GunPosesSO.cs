using Game.Features.Gameplay;
using UnityEngine;

namespace Game.Features.BangA
{
    /// <summary>
    /// Hình cầm súng của một nhân vật, chỉ Bằng Á dùng (Bundles/MiniGames/BangA/Resources/MiniGames/BangA/Guns, mỗi con một file).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Gameplay/Gun Poses", fileName = "bear")]
    public class GunPosesSO : ScriptableObject
    {
        [Tooltip("Tư thế cầm súng (chĩa sang phải)")] public Sprite Gun;
        [Header("Tư thế cầm súng tách lớp, để súng xoay theo hướng ngắm (Tools/CharGen/cut_gun_arm.swift)")]
        [Tooltip("Thân, không có súng")] public Sprite AimBody;
        [Tooltip("Súng, xoay quanh AimPivot")] public Sprite AimGun;
        [Tooltip("Cẳng tay, nằm đè lên súng")] public Sprite AimHand;
        [Tooltip("Cổ tay, theo ảnh 512×512, gốc ở góc trên bên trái")] public Vector2 AimPivot;
        [Tooltip("Độ ngước sẵn của súng trong hình")] public float AimAngle;

        public static string PathOf(CharacterData c) => "MiniGames/BangA/Guns/" + c.Id;
        /// <summary>Hình thắng cầm súng, chỉ nạp cho đúng người thắng.</summary>
        public static string WinPathOf(CharacterData c) => $"MiniGames/BangA/Win/char_{c.Id}_win";
    }
}
