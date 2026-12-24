using System.Collections.Generic;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using TMPro;
using UnityEngine;

namespace Game.Features.Party
{
    /// <summary>Kết quả một màn (SV08): ai đi tiếp, ai bị loại và vì sao, màn sau chơi gì.</summary>
    public class RoundResultUI : BaseUI
    {
        [SerializeField] TMP_Text _title;
        [SerializeField] PlayerCellView[] _safe;
        [SerializeField] PlayerCellView _out;
        [SerializeField] TMP_Text _reason;
        [SerializeField] TMP_Text _next;

        public void Bind(string title, IList<(string name, Sprite avatar, int? score)> safe, (string name, Sprite avatar, int? score) lost, string reason)
        {
            _title.text = title;
            for (int i = 0; i < _safe.Length; i++)
            {
                _safe[i].gameObject.SetActive(i < safe.Count);
                if (i < safe.Count) _safe[i].Bind(safe[i].name, safe[i].avatar, safe[i].score);
            }
            _out.Bind(lost.name, lost.avatar, lost.score);
            _reason.text = reason;
            var cell = _out.transform;
            Tweener.Run(700, k => cell.localEulerAngles = new Vector3(0, 0, 14 * Mathf.Sin(k * Mathf.PI * 5) * (1 - k)), () => cell.localEulerAngles = Vector3.zero, this, unscaled: true);
        }

        public void SetNext(string text) { if (_next.text != text) _next.text = text; }
    }
}
