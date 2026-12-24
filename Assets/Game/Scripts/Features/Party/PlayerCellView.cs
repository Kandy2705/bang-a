using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>Một người ở màn kết quả (prefab SvPlayerCell): ảnh đầu, tên, dấu đi tiếp hoặc bị loại, điểm nếu trò có tính điểm.</summary>
    public class PlayerCellView : MonoBehaviour
    {
        [SerializeField] Image _avatar;
        [SerializeField] TMP_Text _name;
        [SerializeField] GameObject _score;
        [SerializeField] TMP_Text _scoreText;

        public void Bind(string rich, Sprite avatar, int? score)
        {
            _avatar.sprite = avatar;
            _name.text = rich;
            _score.SetActive(score.HasValue);
            if (score.HasValue) _scoreText.text = score.Value.ToString();
        }
    }
}
