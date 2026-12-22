using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Một dòng bảng điểm trong ván: ảnh đầu trong khung tròn, tên, điểm. Người dẫn đầu: nền sáng, chữ vàng, vương miện.</summary>
    public class ScoreRowView : MonoBehaviour
    {
        [SerializeField] Image _bg;
        [SerializeField] Image _frame;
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
            _bg.enabled = leader;
            _crown.gameObject.SetActive(leader);
            _frame.enabled = !leader;
            var c = leader ? _leadColor : me ? _meColor : Color.white;
            _name.color = _score.color = c;
        }
    }
}
