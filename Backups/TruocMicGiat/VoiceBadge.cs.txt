using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Online.Voice
{
    /// <summary>
    /// Biểu tượng mic nhỏ cạnh một người chơi: gạch chéo khi tắt mic, xanh và phập phồng khi đang nói,
    /// đỏ khi bạn đã tắt tiếng người đó. Bot và người chưa vào kênh nói thì ẩn.
    /// </summary>
    public class VoiceBadge : MonoBehaviour
    {
        static readonly Color Talk = new Color(.45f, 1f, .55f), Mute = new Color(1f, .45f, .45f), Idle = new Color(1, 1, 1, .65f);

        Image _img;
        Sprite _on, _off;
        string _id = "";
        bool _mic;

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

        void Awake()
        {
            _img = GetComponent<Image>();
            _img.raycastTarget = false;
            _img.preserveAspect = true;
            _on = Resources.Load<Sprite>("SoundUI/ico_mic_on");
            _off = Resources.Load<Sprite>("SoundUI/ico_mic_off");
        }

        public void Bind(string voiceId, bool micOn)
        {
            _id = voiceId ?? ""; _mic = micOn;
            Refresh();
        }

        void Update() => Refresh();

        void Refresh()
        {
            _img.enabled = _id.Length > 0;
            if (_id.Length == 0) return;
            bool muted = VoiceChat.IsMuted(_id);
            bool talk = !muted && VoiceChat.IsSpeaking(_id);
            _img.sprite = muted || !(_mic || talk) ? _off : _on;
            _img.color = muted ? Mute : talk ? Talk : _mic ? Color.white : Idle;
            transform.localScale = Vector3.one * (talk ? 1.3f + .12f * Mathf.Sin(Time.unscaledTime * 14) : 1f);
        }
    }
}
