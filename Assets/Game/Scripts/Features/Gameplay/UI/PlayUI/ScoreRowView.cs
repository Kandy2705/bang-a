using System;
using Game.Features.Online.Voice;
using Game.Foundation.UI.Common;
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

        /// <summary>Chạm vào dòng này (để tắt/mở tiếng người đó).</summary>
        public event Action Clicked;
        VoiceBadge _voice;

        /// <summary>Biểu tượng mic ở góc ảnh đầu. voiceId rỗng (bot) thì ẩn.</summary>
        public void SetVoice(string voiceId, bool micOn)
        {
            if (_voice == null)
            {
                _voice = VoiceBadge.For((RectTransform)transform, new Vector2(54, -14), 34);
                if (GetComponent<Graphic>() == null) gameObject.AddComponent<Image>().color = Color.clear;   // để nhận chạm
                var press = GetComponent<PressArea>();
                if (press == null) press = gameObject.AddComponent<PressArea>();
                press.Quiet = true;
                press.Click += () => Clicked?.Invoke();
            }
            _voice.Bind(voiceId, micOn);
        }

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
