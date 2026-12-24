using System;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>Báo riêng cho người vừa bị loại (SV09): vì sao, hạng mấy, xem tiếp hay rời phòng.</summary>
    public class EliminatedUI : BaseUI
    {
        [SerializeField] Image _avatar;
        [SerializeField] TMP_Text _reason;
        [SerializeField] TMP_Text _rank;
        [SerializeField] ChunkyButton _watch;
        [SerializeField] ChunkyButton _leave;

        public event Action WatchRequested, LeaveRequested;

        void Awake()
        {
            _watch.Clicked += () => WatchRequested?.Invoke();
            _leave.Clicked += () => LeaveRequested?.Invoke();
        }

        public void Bind(Sprite avatar, string reason, int rank, int people)
        {
            _avatar.sprite = avatar;
            _reason.text = reason;
            _rank.text = $"Hạng {rank} / {people}";
        }
    }
}
