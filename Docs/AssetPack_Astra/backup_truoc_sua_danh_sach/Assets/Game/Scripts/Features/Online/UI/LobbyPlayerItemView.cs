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

        public void Bind(string name, CharacterData look, string tagRich, bool me, bool faded, bool host)
        {
            if (look != null) _face.sprite = look.Avatar != null ? look.Avatar : look.Normal;
            _name.text = name;
            _tag.text = tagRich;
            _crown.SetActive(host);
            _bg.color = me ? new Color(1f, .95f, .75f) : Color.white;
            _face.color = faded ? new Color(1, 1, 1, .7f) : Color.white;
        }
    }
}
