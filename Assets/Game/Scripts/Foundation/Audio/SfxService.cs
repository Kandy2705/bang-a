using UnityEngine;

namespace Game.Foundation.Audio
{
    /// <summary>Phát hiệu ứng âm thanh và nhạc nền. Nhạc được vặn nhỏ (Duck) khi đồng hồ bấm Á đang chạy.</summary>
    public class SfxService : MonoBehaviour
    {
        [SerializeField] AudioConfigSO _config;
        [SerializeField] AudioSource _source;
        [SerializeField] AudioSource _music;
        public bool Muted;

        bool _ducked;
        float _duck = 1;

        public void Construct(AudioConfigSO config) { _config = config; }

        void Awake()
        {
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            if (_music == null) _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false; _music.loop = true;
        }

        void Play(AudioClip c, float vol = 1f) { if (!Muted && c != null && _config != null) _source.PlayOneShot(c, vol * _config.Volume); }
        static AudioClip Pick(AudioClip[] a) => a == null || a.Length == 0 ? null : a[Random.Range(0, a.Length)];

        public void Bang() => Play(Pick(_config?.Bang));
        public void Aa() => Play(Pick(_config?.Aa), .9f);
        public void Fail() => Play(_config?.Fail);
        public void Ding() => Play(_config?.Ding);
        public void Win() => Play(_config?.Win);
        public void Tick() => Play(_config?.Tick, .6f);

        /* ---------- nhạc nền ---------- */
        public void PlayMusic()
        {
            if (_config == null || _config.Music == null || _music.isPlaying) return;
            _music.clip = _config.Music;
            _music.Play();
        }

        public void StopMusic() => _music.Stop();

        /// <summary>Vặn nhỏ nhạc để nghe rõ tiếng Á (bật khi đồng hồ phản ứng chạy, tắt khi xong).</summary>
        public void Duck(bool on) => _ducked = on;

        void Update()
        {
            if (_config == null) return;
            float target = _ducked ? _config.DuckedVolume : 1f;
            float step = Time.unscaledDeltaTime / Mathf.Max(.01f, _config.DuckFade);
            _duck = Mathf.MoveTowards(_duck, target, step);
            _music.volume = Muted ? 0 : _config.MusicVolume * _duck;
        }
    }
}
