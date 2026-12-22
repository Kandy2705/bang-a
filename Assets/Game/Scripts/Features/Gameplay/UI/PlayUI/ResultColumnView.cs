using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Một cột trong popup kết quả lượt: hình nhân vật, bảng tên, điểm thay đổi (+N xanh / −1 đỏ).</summary>
    public class ResultColumnView : MonoBehaviour
    {
        [SerializeField] Image _body;
        [SerializeField] TMP_Text _name;
        [SerializeField] TMP_Text _delta;
        [SerializeField] Color _plus = new Color(.235f, .765f, .353f);
        [SerializeField] Color _minus = new Color(.918f, .282f, .282f);

        public void Bind(Sprite body, string playerName, int delta, string note)
        {
            _body.sprite = body;
            _name.text = playerName;
            if (delta != 0) { _delta.text = delta > 0 ? "+" + delta : "−" + (-delta); _delta.color = delta > 0 ? _plus : _minus; }
            else { _delta.text = note; _delta.color = _minus; }
        }
    }
}
