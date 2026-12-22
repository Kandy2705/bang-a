using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if BANGA_VIVOX
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
#endif

namespace Game.Features.Online.Voice
{
    public enum EVoiceState { Off, Connecting, Ready, Failed }

    /// <summary>
    /// Nói chuyện trong phòng bằng Vivox (Unity Gaming Services). Vào phòng game thì tự vào kênh nói để nghe,
    /// mic luôn tắt cho tới khi người chơi bấm mở. Lỗi ở đây không bao giờ làm hỏng ván chơi.
    /// Cờ BANGA_VIVOX tự bật khi project có gói com.unity.services.vivox (xem Game.asmdef).
    /// </summary>
    public static class VoiceChat
    {
        public static EVoiceState State { get; private set; }
        /// <summary>Mic của bạn đang mở và mọi người nghe được.</summary>
        public static bool MicOn { get; private set; }
        /// <summary>Mã của bạn trong kênh nói; gửi cho server để máy khác biết ai đang nói.</summary>
        public static string MyId { get; private set; } = "";
        public static event Action Changed;
        /// <summary>Câu ngắn cần báo cho người chơi (chưa cho phép mic, không kết nối được...).</summary>
        public static event Action<string> Notice;

        static string _want = "";      // kênh đang muốn ở; rỗng là không ở kênh nào
        static string _joined = "";
        static bool _syncing, _askingMic;
        static readonly HashSet<string> Muted = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            State = EVoiceState.Off; MicOn = false; MyId = "";
            Changed = null; Notice = null;
            _want = _joined = ""; _syncing = _askingMic = false;
            Muted.Clear();
            ResetBackend();
        }

        static void Set(EVoiceState s) { if (State == s) return; State = s; Changed?.Invoke(); }

        /// <summary>Vào kênh nói của phòng. Gọi lại với cùng kênh thì không làm gì.</summary>
        public static void Enter(string channel)
        {
            if (string.IsNullOrEmpty(channel)) { Exit(); return; }
            if (_want == channel) return;
            _want = channel;
            CloseMic();
            _ = Sync();
        }

        /// <summary>Rời kênh nói và tắt mic.</summary>
        public static void Exit()
        {
            if (_want.Length == 0) return;
            _want = "";
            CloseMic();
            Muted.Clear();
            _ = Sync();
        }

        static void CloseMic()
        {
            if (!MicOn) return;
            MicOn = false;
            BackendMic(false);
            Changed?.Invoke();
        }

        /// <summary>Đưa kênh đang ở về đúng kênh muốn ở. Vào/ra dồn dập vẫn chỉ chạy một lượt một.</summary>
        static async Task Sync()
        {
            if (_syncing) return;
            _syncing = true;
            try
            {
                while (_joined != _want)
                {
                    if (_joined.Length > 0)
                    {
                        var old = _joined;
                        _joined = "";
                        try { await BackendLeave(old); } catch (Exception e) { Debug.LogWarning("[Voice] Rời kênh lỗi: " + e.Message); }
                        continue;
                    }
                    var target = _want;
                    Set(EVoiceState.Connecting);
                    try { await BackendJoin(target); }
                    catch (Exception) when (target != _want) { continue; }   // đã đổi phòng trong lúc chờ
                    _joined = target;
                }
                Set(_joined.Length > 0 ? EVoiceState.Ready : EVoiceState.Off);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Voice] Không vào được kênh nói: " + e);
                Set(_want.Length > 0 ? EVoiceState.Failed : EVoiceState.Off);
            }
            finally { _syncing = false; }
        }

        /// <summary>Nút mic: mở hoặc tắt. Lần mở đầu tiên sẽ hỏi quyền dùng mic. Đang lỗi thì bấm là thử kết nối lại.</summary>
        public static async void ToggleMic()
        {
            if (MicOn) { CloseMic(); return; }
            if (_askingMic) return;
            if (!Installed) { Notice?.Invoke("Chưa cài gói Vivox nên chưa nói chuyện được"); return; }
            if (_want.Length == 0) { Notice?.Invoke("Server đang là bản cũ, chưa có kênh nói"); return; }
            _askingMic = true;
            try
            {
                if (State == EVoiceState.Failed)
                {
                    Notice?.Invoke("Đang kết nối lại kênh nói…");
                    await Sync();
                }
                if (State == EVoiceState.Connecting) { Notice?.Invoke("Đang vào kênh nói, bấm lại sau vài giây"); return; }
                if (State != EVoiceState.Ready) { Notice?.Invoke("Không vào được kênh nói. Kiểm tra internet"); return; }

                bool had = HasMicPermission;
                if (!had && !await AskMicPermission()) { Notice?.Invoke("Chưa được phép dùng mic. Hãy cho phép trong Cài đặt của máy"); return; }
                var channel = _want;
                if (!WebHost.IsWeb && !had && channel.Length > 0 && _joined == channel && !_syncing)
                {
                    // vừa được cấp quyền: vào lại kênh thì mic mới chạy
                    _syncing = true;
                    try { await BackendLeave(channel); _joined = ""; }
                    finally { _syncing = false; }
                    await Sync();
                }
                if (State != EVoiceState.Ready || _want != channel || channel.Length == 0)
                {
                    if (WebHost.IsWeb) BackendMic(false);   // vừa mở mic trình duyệt mà đã rời phòng
                    return;
                }
                BackendMic(true);
                MicOn = true;
                Changed?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Voice] Mở mic lỗi: " + e);
                Notice?.Invoke("Không mở được mic");
            }
            finally { _askingMic = false; }
        }

        /* ---------- quyền mic ---------- */
        static bool HasMicPermission
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
#else
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;   // trình duyệt tự nhớ quyền; lần nào mở cũng đi qua AskMicPermission để bật mic
#else
                return Application.HasUserAuthorization(UserAuthorization.Microphone);
#endif
#endif
            }
        }

        static Task<bool> AskMicPermission()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return WebHost.OpenMic();
#else
            var done = new TaskCompletionSource<bool>();
#if UNITY_ANDROID && !UNITY_EDITOR
            var cb = new UnityEngine.Android.PermissionCallbacks();
            cb.PermissionGranted += _ => done.TrySetResult(true);
            cb.PermissionDenied += _ => done.TrySetResult(false);
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, cb);
#else
            var op = Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (op == null) done.TrySetResult(HasMicPermission);
            else op.completed += _ => done.TrySetResult(HasMicPermission);
#endif
            return done.Task;
#endif
        }

        /* ---------- từng người ---------- */
        public static bool IsMuted(string id) => !string.IsNullOrEmpty(id) && Muted.Contains(id);

        /// <summary>Tắt/mở tiếng một người, chỉ trên máy này. Trả về true nếu đang tắt.</summary>
        public static bool ToggleMute(string id)
        {
            if (string.IsNullOrEmpty(id) || id == MyId) return false;
            bool mute = Muted.Add(id);
            if (!mute) Muted.Remove(id);
            BackendMute(id, mute);
            Changed?.Invoke();
            return mute;
        }

        /* ---------- Vivox ---------- */
#if BANGA_VIVOX
        public static readonly bool Installed = true;
        static readonly Dictionary<string, VivoxParticipant> People = new Dictionary<string, VivoxParticipant>();
        static bool _hooked;

        static void ResetBackend() { People.Clear(); _hooked = false; }

        static async Task Login()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var opt = new InitializationOptions();
                // Editor và bản build trên cùng một máy phải là hai người khác nhau
                if (Application.isEditor) opt.SetProfile("editor");
                await UnityServices.InitializeAsync(opt);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            var v = VivoxService.Instance;
            if (!_hooked)
            {
                await v.InitializeAsync();
                v.ParticipantAddedToChannel -= OnAdded; v.ParticipantAddedToChannel += OnAdded;
                v.ParticipantRemovedFromChannel -= OnRemoved; v.ParticipantRemovedFromChannel += OnRemoved;
                v.ChannelLeft -= OnChannelLeft; v.ChannelLeft += OnChannelLeft;
                _hooked = true;
            }
            // mặc định Vivox chỉ báo lúc bắt đầu/ngừng nói; cần độ to liên tục để vạch xanh trong mic lên xuống theo tiếng
            var login = new LoginOptions { ParticipantUpdateFrequency = ParticipantPropertyUpdateFrequency.TenPerSecond };
#if UNITY_WEBGL && !UNITY_EDITOR
            // Vivox 16.13 trên web: LoginAsync đăng nhập được nhưng không bao giờ báo xong, nên tự nhìn IsLoggedIn
            if (!v.IsLoggedIn)
            {
                _ = v.LoginAsync(login);
                for (float until = Time.realtimeSinceStartup + 20; !v.IsLoggedIn;)
                {
                    if (Time.realtimeSinceStartup > until) throw new TimeoutException("Vivox không đăng nhập được sau 20 giây");
                    await Awaitable.NextFrameAsync();
                }
            }
#else
            if (!v.IsLoggedIn) await v.LoginAsync(login);
#endif
            MyId = v.SignedInPlayerId ?? "";
        }

        static async Task BackendJoin(string channel)
        {
            await Login();
            VivoxService.Instance.MuteInputDevice();   // vào kênh chỉ để nghe
            await VivoxService.Instance.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
        }

        static async Task BackendLeave(string channel)
        {
            People.Clear();
            if (VivoxService.Instance != null && VivoxService.Instance.IsLoggedIn) await VivoxService.Instance.LeaveChannelAsync(channel);
        }

        static void BackendMic(bool on)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!on) WebHost.CloseMic();   // nút tắt của Vivox không có tác dụng trên web
            return;
#else
            if (!_hooked || !VivoxService.Instance.IsLoggedIn) return;
            if (on) VivoxService.Instance.UnmuteInputDevice(); else VivoxService.Instance.MuteInputDevice();
#endif
        }

        static void BackendMute(string id, bool mute)
        {
            if (!People.TryGetValue(id, out var p)) return;
            if (mute) p.MutePlayerLocally(); else p.UnmutePlayerLocally();
        }

        static void OnAdded(VivoxParticipant p)
        {
            People[p.PlayerId] = p;
            if (!p.IsSelf && Muted.Contains(p.PlayerId)) p.MutePlayerLocally();
        }

        static void OnRemoved(VivoxParticipant p) => People.Remove(p.PlayerId);

        /// <summary>Rớt khỏi kênh ngoài ý muốn (mất internet): báo lỗi để nút mic cho thử lại.</summary>
        static void OnChannelLeft(string channel)
        {
            if (_syncing || channel != _joined) return;
            _joined = "";
            People.Clear();
            MicOn = false;
            State = EVoiceState.Failed;
            Changed?.Invoke();
        }

        public static bool IsSpeaking(string id)
        {
            if (string.IsNullOrEmpty(id) || !People.TryGetValue(id, out var p)) return false;
            return p.SpeechDetected && !Muted.Contains(id) && (id != MyId || MicOn);
        }

        /// <summary>Độ to của tiếng đang nhận từ người này, 0 (im) tới 1 (rất to). Id của bạn: độ to mic của bạn.</summary>
        public static float Level(string id) =>
#if UNITY_WEBGL && !UNITY_EDITOR
            id == MyId && id.Length > 0 ? WebHost.MicLevel :   // Vivox web không báo độ to từng người, chỉ đo được mic của mình
#endif
            IsSpeaking(id) ? Mathf.Clamp01((float)People[id].AudioEnergy) : 0;

        public static bool OthersSpeaking
        {
            get
            {
                foreach (var kv in People) if (kv.Key != MyId && IsSpeaking(kv.Key)) return true;
                return false;
            }
        }
#else
        public static readonly bool Installed = false;
        static void ResetBackend() { }
        static Task BackendJoin(string channel) => throw new InvalidOperationException("chưa cài gói com.unity.services.vivox");
        static Task BackendLeave(string channel) => Task.CompletedTask;
        static void BackendMic(bool on) { }
        static void BackendMute(string id, bool mute) { }
        public static bool IsSpeaking(string id) => false;
        public static float Level(string id) => 0;
        public static bool OthersSpeaking => false;
#endif
    }
}
