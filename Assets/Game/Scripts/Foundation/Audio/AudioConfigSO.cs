using UnityEngine;

namespace Game.Foundation.Audio
{
    /// <summary>Âm thanh dùng chung, luôn nạp sẵn. Tiếng riêng của trò nào thì gán ở prefab màn chơi của trò đó.</summary>
    [CreateAssetMenu(menuName = "Game/Audio/Audio Config", fileName = "AudioConfig")]
    public class AudioConfigSO : ScriptableObject
    {
        [Header("Hiệu ứng")]
        public AudioClip Fail, Ding, Win, Tick;
        [Tooltip("Tiếng bấm nút. Để trống thì game tự tạo một tiếng tách ngắn.")]
        public AudioClip Click;
        [Range(0, 1)] public float Volume = 1f;

        [Header("Nhạc nền")]
        public AudioClip Music;
        [Range(0, 1)] public float MusicVolume = .45f;
        [Tooltip("Âm lượng nhạc khi đồng hồ bấm Á đang chạy (so với MusicVolume)")]
        [Range(0, 1)] public float DuckedVolume = .25f;
        [Tooltip("Thời gian vặn nhỏ/to nhạc, giây")] public float DuckFade = .25f;
    }
}
