using System;
using Game.Features.MiniGames;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>Thẻ một trò ở màn Luật chơi (prefab SvGameCard): hình, tên, số người chơi được, luật ngắn. Chạm để chọn hoặc bỏ.</summary>
    public class GameCardView : MonoBehaviour
    {
        [SerializeField] Image _back;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _name;
        [SerializeField] TMP_Text _people;
        [SerializeField] TMP_Text _rule;
        [Tooltip("Thay cho luật ngắn khi không đủ người")] [SerializeField] TMP_Text _need;
        [SerializeField] GameObject _tick;
        [SerializeField] GameObject _lock;
        [SerializeField] PressArea _press;
        [SerializeField] Color _offColor = new Color(.86f, .83f, .8f);

        public event Action Clicked;

        void Awake() => _press.Click += () => Clicked?.Invoke();

        public void Bind(MiniGameSO game, Sprite icon)
        {
            _icon.sprite = icon; _icon.enabled = icon != null;
            _name.text = game.Title;
            _people.text = $"{game.MinPlayers} - {game.MaxPlayers} người";
            _rule.text = game.ShortRule;
        }

        /// <param name="need">Lý do không chọn được, rỗng nếu chọn được.</param>
        public void SetState(bool on, string need)
        {
            bool locked = !string.IsNullOrEmpty(need);
            _tick.SetActive(on && !locked); _lock.SetActive(locked);
            _rule.gameObject.SetActive(!locked); _need.gameObject.SetActive(locked);
            _need.text = need ?? "";
            _back.color = on && !locked ? Color.white : _offColor;
            _icon.color = locked ? new Color(.55f, .53f, .6f) : on ? Color.white : new Color(1, 1, 1, .6f);
        }
    }
}
