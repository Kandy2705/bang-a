using Game.Foundation.UI.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Online.Voice
{
    /// <summary>
    /// Nút tròn mở/tắt mic. Hình: Assets/Game/Resources/SoundUI/mic_on, mic_off (thay file là đổi hình).
    /// Nằm sẵn trong prefab PlayUI và OnlineUI (MicButton) để kéo chỉnh tay; prefab chưa có thì tạo lúc chạy.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(PressArea))]
    public class MicButton : MonoBehaviour
    {
        public const string NodeName = "MicButton";

        Image _img;
        Sprite _on, _off;
        bool _down;

        void Awake()
        {
            _img = GetComponent<Image>();
            _on = Resources.Load<Sprite>("SoundUI/mic_on");
            _off = Resources.Load<Sprite>("SoundUI/mic_off");
            var press = GetComponent<PressArea>();
            press.Down += () => _down = true;
            press.Up += () => _down = false;
            press.Click += VoiceChat.ToggleMic;
        }

        void OnEnable() { _down = false; VoiceChat.Changed += Refresh; Refresh(); }
        void OnDisable() => VoiceChat.Changed -= Refresh;

        void Refresh()
        {
            var sp = VoiceChat.MicOn ? _on : _off;
            if (sp != null) _img.sprite = sp;
            _img.color = VoiceChat.State == EVoiceState.Ready ? Color.white : new Color(1, 1, 1, .6f);   // chưa vào được kênh: mờ
        }

        void Update()
        {
            // bạn đang nói và mic có nhận tiếng: nút phập phồng
            float k = _down ? .92f : 1f;
            if (VoiceChat.MicOn && VoiceChat.IsSpeaking(VoiceChat.MyId)) k *= 1.05f + .05f * Mathf.Sin(Time.unscaledTime * 14);
            transform.localScale = Vector3.one * k;
        }

        /// <summary>Tạo nút cạnh <paramref name="beside"/> (cùng neo, cùng cỡ), lệch ngang <paramref name="dx"/>.</summary>
        public static MicButton Build(RectTransform beside, float dx)
        {
            var go = new GameObject(NodeName, typeof(RectTransform), typeof(Image), typeof(PressArea), typeof(MicButton));
            var rt = (RectTransform)go.transform;
            rt.SetParent(beside.parent, false);
            rt.SetSiblingIndex(beside.GetSiblingIndex() + 1);
            rt.anchorMin = beside.anchorMin; rt.anchorMax = beside.anchorMax; rt.pivot = beside.pivot;
            rt.sizeDelta = beside.sizeDelta;
            rt.anchoredPosition = beside.anchoredPosition + new Vector2(dx, 0);
            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>("SoundUI/mic_off");
            img.preserveAspect = true;
            return go.GetComponent<MicButton>();
        }

        /// <summary>Chưa có nút trong prefab thì tạo tạm lúc chạy.</summary>
        public static void Ensure(RectTransform beside, float dx)
        {
            if (beside != null && beside.parent.Find(NodeName) == null) Build(beside, dx);
        }
    }
}
