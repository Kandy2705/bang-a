using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Online.Voice
{
    /// <summary>
    /// Vạch xanh nằm trong đầu mic, dâng lên hạ xuống theo độ to của tiếng nói; im thì biến mất.
    /// Hình: Assets/Game/Resources/SoundUI/mic_level (đúng hình đầu mic, thay file là đổi hình).
    /// </summary>
    public class VoiceMeter
    {
        /// <summary>Nhỏ hơn 1 thì tiếng nhỏ cũng dâng rõ; bằng 1 thì dâng đúng theo độ to.</summary>
        const float Curve = .6f;
        const float Attack = 35f, Release = 9f;   // dâng lên nhanh, hạ xuống chậm hơn

        readonly Image _fill;
        float _v;

        /// <summary><paramref name="head"/>: vị trí đầu mic trong hình, tính theo tỉ lệ 0..1 từ góc trái dưới.</summary>
        public VoiceMeter(Transform icon, Rect head)
        {
            var go = new GameObject("Level", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(icon, false);
            rt.anchorMin = head.min; rt.anchorMax = head.max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _fill = go.GetComponent<Image>();
            _fill.raycastTarget = false;
            _fill.sprite = Resources.Load<Sprite>("SoundUI/mic_level");
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Vertical;
            _fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            Reset();
        }

        /// <summary>Gọi mỗi khung hình với độ to 0..1.</summary>
        public void Show(float level)
        {
            float target = level > 0 ? Mathf.Pow(level, Curve) : 0;
            _v = Mathf.Lerp(_v, target, 1 - Mathf.Exp(-(target > _v ? Attack : Release) * Time.unscaledDeltaTime));
            if (target == 0 && _v < .02f) _v = 0;
            _fill.enabled = _v > 0 && _fill.sprite != null;
            _fill.fillAmount = _v;
        }

        public void Reset() { _v = 0; _fill.fillAmount = 0; _fill.enabled = false; }
    }

    /// <summary>
    /// Biểu tượng mic nhỏ cạnh một người chơi: gạch chéo khi tắt mic, đang nói thì đầu mic có vạch xanh lên xuống theo tiếng,
    /// đỏ khi bạn đã tắt tiếng người đó. Bot và người chưa vào kênh nói thì ẩn.
    /// </summary>
    public class VoiceBadge : MonoBehaviour
    {
        static readonly Rect Head = Rect.MinMaxRect(.3577f, .4077f, .6423f, .9154f);   // đầu mic trong ico_mic_on
        static readonly Color Mute = new Color(1f, .45f, .45f), Idle = new Color(1, 1, 1, .65f);

        Image _img;
        Sprite _on, _off;
        string _id = "";
        bool _mic;
        VoiceMeter _meter;
        float _size = 1;

        /// <summary>Lấy biểu tượng có sẵn trong <paramref name="parent"/>, chưa có thì tạo (pos tính từ neo trái-giữa).</summary>
        public static VoiceBadge For(RectTransform parent, Vector2 pos, float size)
        {
            var t = parent.Find("VoiceBadge");
            VoiceBadge b = t != null ? t.GetComponent<VoiceBadge>() : null;
            if (b == null)
            {
                var go = new GameObject("VoiceBadge", typeof(RectTransform), typeof(Image), typeof(VoiceBadge));
                go.transform.SetParent(parent, false);
                b = go.GetComponent<VoiceBadge>();
            }
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, .5f);
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.one * size;
            rt.SetAsLastSibling();
            return b;
        }

        void Awake() => Init();

        /// <summary>Bind có thể được gọi khi bảng cha còn ẩn, lúc đó Awake chưa chạy.</summary>
        void Init()
        {
            if (_img != null) return;
            _img = GetComponent<Image>();
            _img.raycastTarget = false;
            _img.preserveAspect = true;
            _on = Resources.Load<Sprite>("SoundUI/ico_mic_on");
            _off = Resources.Load<Sprite>("SoundUI/ico_mic_off");
            _meter = new VoiceMeter(transform, Head);
        }

        public void Bind(string voiceId, bool micOn)
        {
            Init();
            voiceId = voiceId ?? "";
            if (voiceId != _id) _meter.Reset();   // hàng này vừa chuyển sang người khác
            _id = voiceId; _mic = micOn;
            Refresh();
        }

        void Update()
        {
            Refresh();
            if (_id.Length > 0) _meter.Show(VoiceChat.Level(_id));
            // đang nói thì biểu tượng to hơn chút cho dễ thấy vạch xanh
            _size = Mathf.Lerp(_size, _id.Length > 0 && VoiceChat.IsSpeaking(_id) ? 1.35f : 1f, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * _size;
        }

        void Refresh()
        {
            _img.enabled = _id.Length > 0;
            if (_id.Length == 0) return;
            bool muted = VoiceChat.IsMuted(_id);
            bool talk = !muted && VoiceChat.IsSpeaking(_id);
            _img.sprite = muted || !(_mic || talk) ? _off : _on;
            _img.color = muted ? Mute : talk || _mic ? Color.white : Idle;
        }
    }
}
