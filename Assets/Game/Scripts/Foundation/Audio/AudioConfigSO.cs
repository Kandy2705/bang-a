using UnityEngine;

namespace Game.Foundation.Audio
{
    /// <summary>Bộ âm thanh của game. Tiếng Bang và Á có nhiều biến thể, phát ngẫu nhiên.</summary>
    [CreateAssetMenu(menuName = "Game/Audio/Audio Config", fileName = "AudioConfig")]
    public class AudioConfigSO : ScriptableObject
    {
        [Header("Hiệu ứng")]
        public AudioClip[] Bang;
        public AudioClip[] Aa;
        public AudioClip Fail, Ding, Win, Tick;
        [Tooltip("Tiếng bấm nút. Để trống thì game tự tạo một tiếng tách ngắn.")]
        public AudioClip Click;
        [Range(0, 1)] public float Volume = 1f;

        [Header("Bom chuyền tay")]
        [Tooltip("Ngòi cháy xì xì, phát lặp lại")] public AudioClip BombFuse;
        public AudioClip BombThrow, BombCatch, BombBoom;

        [Header("Nhạc nền")]
        public AudioClip Music;
        [Range(0, 1)] public float MusicVolume = .45f;
        [Tooltip("Âm lượng nhạc khi đồng hồ bấm Á đang chạy (so với MusicVolume)")]
        [Range(0, 1)] public float DuckedVolume = .25f;
        [Tooltip("Thời gian vặn nhỏ/to nhạc, giây")] public float DuckFade = .25f;
    }
}
