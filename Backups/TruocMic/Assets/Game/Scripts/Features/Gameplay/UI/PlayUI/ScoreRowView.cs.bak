using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Một dòng bảng điểm trong ván: ảnh đầu, tên, điểm. Người dẫn đầu: vương miện thay ảnh đầu, chữ vàng, gạch mảnh bên dưới.</summary>
    public class ScoreRowView : MonoBehaviour
    {
        [SerializeField] Image _divider;
        [SerializeField] Image _avatar;
        [SerializeField] Image _crown;
        [SerializeField] TMP_Text _name;
        [SerializeField] TMP_Text _score;
        [SerializeField] Color _leadColor = new Color(1f, .824f, .247f);
        [SerializeField] Color _meColor = new Color(1f, .561f, .671f);

        public void Bind(string playerName, Sprite avatar, int score, bool leader, bool me)
        {
            _avatar.sprite = avatar;
            _name.text = playerName;
            _score.text = score.ToString();
            _divider.enabled = leader;
            _crown.gameObject.SetActive(leader);
            _avatar.enabled = !leader;   // vương miện đứng thay ảnh đầu của người dẫn đầu
            var c = leader ? _leadColor : me ? _meColor : Color.white;
            _name.color = _score.color = c;
        }
    }
}
