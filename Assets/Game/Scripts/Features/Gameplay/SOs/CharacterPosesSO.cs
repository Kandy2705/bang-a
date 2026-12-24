using UnityEngine;

namespace Game.Features.Gameplay
{
    /// <summary>
    /// Hình của một nhân vật dùng chung cho mọi trò (Bundles/Gameplay/Resources/Characters, mỗi con một file).
    /// Chỉ nạp cho những con đang ngồi trong ván.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Gameplay/Character Poses", fileName = "bear")]
    public class CharacterPosesSO : ScriptableObject
    {
        [Tooltip("Ngồi bình thường")] public Sprite Normal;
        [Tooltip("Giơ hai tay, há miệng (hét Á, ôm bom, reo mừng)")] public Sprite Yell;

        public static string PathOf(CharacterData c) => "Characters/" + c.Id;
    }
}
