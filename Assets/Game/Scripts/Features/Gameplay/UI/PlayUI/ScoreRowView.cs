using System;
using Game.Features.Online.Voice;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Một dòng bảng điểm trong màn Bằng Á (prefab SvScoreRow): ảnh đầu, chấm vàng theo điểm, số điểm. Người thấp nhất nền đỏ.</summary>
    public class ScoreRowView : MonoBehaviour
    {
        [SerializeField] GameObject _low;
        [SerializeField] Image _avatar;
        [SerializeField] Image[] _pips;
        [SerializeField] TMP_Text _score;
        [SerializeField] Color _pipOn = new Color(1f, .788f, .235f);
        [SerializeField] Color _pipOff = new Color(1, 1, 1, .28f);
        [SerializeField] Color _meColor = new Color(.498f, .831f, 1f);

        /// <summary>Chạm vào dòng này (để tắt/mở tiếng người đó).</summary>
        public event Action Clicked;
        public bool Low => _low.activeSelf;
        VoiceBadge _voice;

        /// <summary>Biểu tượng mic ở góc ảnh đầu. voiceId rỗng (bot) thì ẩn.</summary>
        public void SetVoice(string voiceId, bool micOn)
        {
            if (_voice == null)
            {
                _voice = VoiceBadge.For((RectTransform)transform, new Vector2(52, -13), 28);
                if (GetComponent<Graphic>() == null) gameObject.AddComponent<Image>().color = Color.clear;   // để nhận chạm
                var press = GetComponent<PressArea>();
                if (press == null) press = gameObject.AddComponent<PressArea>();
                press.Quiet = true;
                press.Click += () => Clicked?.Invoke();
            }
            _voice.Bind(voiceId, micOn);
        }

        public void Bind(Sprite avatar, int score, bool low, bool me)
        {
            _avatar.sprite = avatar;
            _score.text = score < 0 ? "−" + -score : score.ToString();
            _score.color = me && !low ? _meColor : Color.white;
            _low.SetActive(low);
            for (int i = 0; i < _pips.Length; i++) _pips[i].color = i < score ? _pipOn : _pipOff;
        }
    }
}
