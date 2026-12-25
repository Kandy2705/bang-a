using Game.Features.Gameplay;
using UnityEngine;

namespace Game.Features.LightRace
{
    /// <summary>
    /// Hình nhìn ngang của một nhân vật (Bundles/MiniGames/LightRace/Resources/MiniGames/LightRace/Poses, mỗi con một file).
    /// Dùng lại hình thân của Bằng Á, chỉ nạp những con đang ngồi trong màn.
    /// </summary>
    public class LightPosesSO : ScriptableObject
    {
        [Tooltip("Thân, quay mặt sang phải")] public Sprite Side;
        public static string PathOf(CharacterData c) => "MiniGames/LightRace/Poses/" + c.Id;
    }
}
