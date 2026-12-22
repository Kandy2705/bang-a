using Game.Features.Gameplay;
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
            _crown.SetActive(host);
            _face.gameObject.SetActive(!host);   // chủ phòng: vương miện thay ảnh đầu (như ảnh mẫu)
            _name.color = host ? HostColor : NameColor;
            _bg.color = me ? new Color(1f, .82f, .35f, .35f) : Color.clear;   // dòng của mình: tô vàng nhạt
            _face.color = faded ? new Color(1, 1, 1, .7f) : Color.white;
        }

        /// <summary>Gạch mảnh phía trên dòng (ẩn ở dòng đầu).</summary>
        public void SetDivider(bool on) { if (_divider != null) _divider.SetActive(on); }
    }
}
