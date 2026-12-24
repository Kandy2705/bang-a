using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Một dòng trong bảng xếp hạng cuối ván: hạng, ảnh đầu trong khung tròn, tên, điểm.</summary>
    public class RankItemView : MonoBehaviour
    {
        [SerializeField] Image _background;
        [SerializeField] TMP_Text _position;
        [SerializeField] Image _avatar;
        [SerializeField] TMP_Text _name;
        [SerializeField] TMP_Text _score;

        public void Bind(int position, string playerName, Sprite avatar, int score, bool first, bool showScore = true)
        {
            _position.text = position.ToString();
            _avatar.sprite = avatar;
            _name.text = playerName;
            _score.text = showScore ? score.ToString() : "";
            _background.color = first ? new Color(1f, .93f, .7f) : Color.white;
        }
    }
}
