using System;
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

        /// <summary>Bản đang chạy, để nút bấm ở bất kỳ đâu phát tiếng click.</summary>
        public static SfxService Instance { get; private set; }

        const string KMusic = "banga.musicOn", KSfx = "banga.sfxOn";
        /// <summary>Bật/tắt nhạc nền và hiệu ứng, lưu trên máy này (không ảnh hưởng người khác trong phòng).</summary>
        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(KMusic, 1) == 1;
            set { PlayerPrefs.SetInt(KMusic, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }
        public static bool SfxOn
        {
            get => PlayerPrefs.GetInt(KSfx, 1) == 1;
            set { PlayerPrefs.SetInt(KSfx, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }
        public static event Action Changed;

        bool _musicOn = true, _sfxOn = true;
        AudioClip _click;
        float _lastClick = -1;

        /// <summary>Có người trong phòng đang nói: vặn nhỏ nhạc nền cho dễ nghe.</summary>
        public static bool VoiceActive;

        bool _ducked;
        float _duck = 1;

        public void Construct(AudioConfigSO config) { _config = config; }

        void OnEnable() { Instance = this; Changed += Refresh; Refresh(); }
        void OnDisable() { Changed -= Refresh; if (Instance == this) Instance = null; }
        void Refresh() { _musicOn = MusicOn; _sfxOn = SfxOn; }

        void Awake()
        {
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            if (_music == null) _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false; _music.loop = true;
        }

        void Play(AudioClip c, float vol = 1f) { if (!Muted && _sfxOn && c != null && _config != null) _source.PlayOneShot(c, vol * _config.Volume); }
        static AudioClip Pick(AudioClip[] a) => a == null || a.Length == 0 ? null : a[UnityEngine.Random.Range(0, a.Length)];

        public void Bang() => Play(Pick(_config?.Bang));
        public void Aa() => Play(Pick(_config?.Aa), .9f);
        public void Fail() => Play(_config?.Fail);
        public void Ding() => Play(_config?.Ding);
        public void Win() => Play(_config?.Win);
        public void Tick() => Play(_config?.Tick, .6f);
        public void BombThrow() => Play(_config?.BombThrow, .8f);
        public void BombCatch() => Play(_config?.BombCatch, .7f);
        public void BombBoom() => Play(_config?.BombBoom);

        /* ---------- tiếng lặp (ngòi bom cháy) ---------- */
        AudioSource _loop;
        float _loopVolume;

        /// <summary>Tiếng ngòi cháy, gọi lại để đổi độ to và độ gấp.</summary>
        public void BombFuse(float volume, float pitch)
        {
            var clip = _config?.BombFuse;
            if (clip == null) return;
            if (_loop == null) { _loop = gameObject.AddComponent<AudioSource>(); _loop.playOnAwake = false; _loop.loop = true; }
            _loopVolume = volume; _loop.pitch = pitch;
            if (_loop.isPlaying && _loop.clip == clip) return;
            _loop.clip = clip; _loop.volume = 0;
            _loop.Play();
        }

        public void StopLoop() { if (_loop != null) _loop.Stop(); }

        /// <summary>Tiếng bấm nút (bỏ qua nếu vừa phát cách đây chưa tới 50ms, tránh chồng tiếng).</summary>
        public void Click()
        {
            if (Time.unscaledTime - _lastClick < .05f) return;
            _lastClick = Time.unscaledTime;
            var c = _config != null && _config.Click != null ? _config.Click : (_click ??= MakeClick());
            Play(c, .7f);
        }

        /// <summary>Tiếng "tách" ngắn tự tạo, dùng khi chưa gán file Click trong AudioConfig.</summary>
        static AudioClip MakeClick()
        {
            const int rate = 44100; int n = rate * 45 / 1000;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, f = Mathf.Lerp(1500f, 700f, i / (float)n);
                d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 90f) * .6f;
            }
            var c = AudioClip.Create("click", n, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }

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
            float target = _ducked || VoiceActive ? _config.DuckedVolume : 1f;
            float step = Time.unscaledDeltaTime / Mathf.Max(.01f, _config.DuckFade);
            _duck = Mathf.MoveTowards(_duck, target, step);
            _music.volume = Muted || !_musicOn ? 0 : _config.MusicVolume * _duck;
            if (_loop != null) _loop.volume = Muted || !_sfxOn || Time.timeScale == 0 ? 0 : _loopVolume * _config.Volume;   // tạm dừng thì im
        }
    }
}
