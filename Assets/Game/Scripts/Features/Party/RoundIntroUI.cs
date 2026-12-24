using Game.Foundation.Tween;
using Game.Foundation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>Giới thiệu màn sắp chơi (SV07): màn mấy, trò gì, luật một dòng, đếm 3 2 1. Trò được nạp phía sau trong lúc này.</summary>
    public class RoundIntroUI : BaseUI
    {
        [SerializeField] TMP_Text _round;
        [SerializeField] TMP_Text _title;
        [SerializeField] TMP_Text _rule;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _count;
        [Tooltip("Chỉ hiện cùng số đếm")] [SerializeField] GameObject[] _countMarks;

        int _shown = -1;

        public void Bind(string round, string title, string rule, Sprite icon)
        {
            _round.text = round; _title.text = title; _rule.text = rule;
            _icon.sprite = icon; _icon.enabled = icon != null;
            _shown = -1;
            SetCount(0);
        }

        /// <summary>Số giây còn lại. Ngoài 1 tới 3 thì ẩn. Trả về true khi vừa sang số mới.</summary>
        public bool SetCount(int n)
        {
            if (n < 1 || n > 3) n = 0;
            if (n == _shown) return false;
            _shown = n;
            _count.gameObject.SetActive(n > 0);
            foreach (var m in _countMarks) m.SetActive(n > 0);
            if (n == 0) return false;
            _count.text = n.ToString();
            var rt = _count.rectTransform;
            Tweener.Run(320, k => rt.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .5f, 1 }, new[] { .3f, 1.15f, 1f }), null, this, unscaled: true);
            return true;
        }
    }
}
