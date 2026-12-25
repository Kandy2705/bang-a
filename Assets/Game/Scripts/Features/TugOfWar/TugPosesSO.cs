using Game.Features.Gameplay;
using UnityEngine;

namespace Game.Features.TugOfWar
{
    /// <summary>
    /// Hình nắm dây của một nhân vật (Bundles/MiniGames/TugOfWar/Resources/MiniGames/TugOfWar/Poses, mỗi con một file).
    /// Dùng lại hình thân và cẳng tay của Bằng Á, chỉ nạp những con đang ngồi trong màn.
    /// </summary>
    public class TugPosesSO : ScriptableObject
    {
        [Tooltip("Thân, quay mặt sang phải")] public Sprite Body;
        [Tooltip("Cẳng tay, nằm đè lên dây")] public Sprite Hand;
        [Tooltip("Chỗ nắm dây, tính theo hình 512 (góc trên bên trái là 0, 0)")] public Vector2 Grip = new Vector2(310, 350);

        public Vector2 Pivot => new Vector2(Grip.x / 512, 1 - Grip.y / 512);
        public static string PathOf(CharacterData c) => "MiniGames/TugOfWar/Poses/" + c.Id;
    }
}
