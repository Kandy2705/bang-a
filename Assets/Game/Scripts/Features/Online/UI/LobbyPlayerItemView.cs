using System;
using Game.Features.Gameplay;
using Game.Features.Online.Voice;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Online.UI
{
    /// <summary>Một dòng người chơi trong phòng chờ: ảnh đầu trong khung tròn, tên, vương miện cho chủ phòng, nhãn nhỏ (Bot / Bạn).</summary>
    public class LobbyPlayerItemView : MonoBehaviour
    {
        [SerializeField] Image _bg;
        [SerializeField] Image _face;
        [SerializeField] TMP_Text _name;
        [SerializeField] TMP_Text _tag;
        [SerializeField] GameObject _crown;
        [SerializeField] GameObject _divider;

        static readonly Color NameColor = new Color32(0x3D, 0x35, 0x77, 0xFF);
        static readonly Color HostColor = new Color32(0xC2, 0x6A, 0x12, 0xFF);

        public void Bind(string name, CharacterData look, string tagRich, bool me, bool faded, bool host)
        {
            if (look != null) _face.sprite = look.Avatar != null ? look.Avatar : look.Normal;
            _name.text = name;
            _tag.text = tagRich;
            var off = _name.rectTransform.offsetMax;   // chừa chỗ bên phải cho vương miện, mic hoặc nhãn
            _name.rectTransform.offsetMax = new Vector2(host ? -96 : string.IsNullOrEmpty(tagRich) ? -44 : -64, off.y);
            _crown.SetActive(host);
            _face.gameObject.SetActive(true);   // ai cũng hiện ảnh nhân vật đã chọn; vương miện chủ phòng nằm bên phải
            _name.color = host ? HostColor : NameColor;
            _bg.color = Color.clear;   // như ảnh mẫu: mọi dòng nền trong suốt
            _face.color = faded ? new Color(1, 1, 1, .7f) : Color.white;
        }

        /// <summary>Chạm vào dòng này (để tắt/mở tiếng người đó).</summary>
        public event Action Clicked;
        VoiceBadge _voice;

        /// <summary>Biểu tượng mic ở cuối dòng. voiceId rỗng (bot) thì ẩn.</summary>
        public void SetVoice(string voiceId, bool micOn)
        {
            if (_voice == null)
            {
                _voice = VoiceBadge.For((RectTransform)transform, new Vector2(0, 0), 38);
                var vr = (RectTransform)_voice.transform;   // sát mép phải dòng, để không đè lên vương miện
                vr.anchorMin = vr.anchorMax = new Vector2(1, .5f);
                vr.anchoredPosition = new Vector2(-18, 0);
                _bg.raycastTarget = true;
                var press = GetComponent<PressArea>();
                if (press == null) press = gameObject.AddComponent<PressArea>();
                press.Quiet = true;
                press.Click += () => Clicked?.Invoke();
            }
            _voice.Bind(voiceId, micOn);
        }

        /// <summary>Gạch mảnh phía trên dòng (ẩn ở dòng đầu).</summary>
        public void SetDivider(bool on) { if (_divider != null) _divider.SetActive(on); }
    }
}
