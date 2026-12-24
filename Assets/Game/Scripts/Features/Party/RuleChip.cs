using System;
using Game.Foundation.UI.Common;
using UnityEngine;

namespace Game.Features.Party
{
    /// <summary>Một nút chọn ở màn Luật chơi, có ba hình vẽ sẵn: chưa chọn, đang chọn, không chọn được lúc này.</summary>
    public class RuleChip : MonoBehaviour
    {
        [Tooltip("Giá trị của nút này: số người, số màn hoặc độ khó bot")] public int Value;
        [SerializeField] ChunkyButton _off;
        [SerializeField] ChunkyButton _on;
        [SerializeField] GameObject _locked;

        public event Action<int> Clicked;

        void Awake() => _off.Clicked += () => Clicked?.Invoke(Value);

        public void SetState(bool on, bool locked)
        {
            _on.gameObject.SetActive(on);
            _off.gameObject.SetActive(!on && !locked);
            _locked.SetActive(!on && locked);
        }
    }
}
