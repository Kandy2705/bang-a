using System;
using System.Linq;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Party
{
    /// <summary>Thẻ một trò ở màn Luật chơi (prefab GameCard): hình, tên, số người chơi được. Chạm để chọn hoặc bỏ.</summary>
    public class GameCardView : MonoBehaviour
    {
        [SerializeField] Image _back;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _name;
        [SerializeField] TMP_Text _people;
        [SerializeField] GameObject _tick;
        [SerializeField] GameObject _lock;
        [SerializeField] PressArea _press;
        [Tooltip("Màu số người khi không đủ người")] [SerializeField] Color _needColor = new Color(.9f, .3f, .3f);
        [SerializeField] Color _offColor = new Color(.86f, .83f, .8f);

        public event Action Clicked;

        Color _peopleColor;

        void Awake() => _press.Click += () => Clicked?.Invoke();

        public void Bind(MiniGameSO game, Sprite icon)
        {
            _icon.sprite = icon; _icon.enabled = icon != null;
            _name.text = game.Title;
            if (_peopleColor.a == 0) _peopleColor = _people.color;
            _people.text = PartyGames.Find(game.Id)?.EvenOnly == true
                ? string.Join(", ", Enumerable.Range(game.MinPlayers, game.MaxPlayers - game.MinPlayers + 1).Where(n => n % 2 == 0))
                : $"{game.MinPlayers} - {game.MaxPlayers}";
        }

        /// <param name="locked">Số người đang chọn không hợp với trò này: hiện ổ khoá, số người tô đỏ.</param>
        public void SetState(bool on, bool locked)
        {
            _tick.SetActive(on && !locked); _lock.SetActive(locked);
            _people.color = locked ? _needColor : _peopleColor;
            _back.color = on && !locked ? Color.white : _offColor;
            _icon.color = locked ? new Color(.55f, .53f, .6f) : on ? Color.white : new Color(1, 1, 1, .6f);
        }
    }
}
