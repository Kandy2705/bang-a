using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using UnityEngine;

namespace Game.Features.Party
{
    /// <summary>
    /// Màn Luật chơi: chọn trò và số người. Chỉ chủ phòng đổi được, người khác mở ra xem.
    /// Trò nào không hợp số người thì khoá. Không chọn số màn: ván nào cũng chơi tới khi còn một người thắng.
    /// </summary>
    public class RulesUI : BaseUI
    {
        [SerializeField] PressArea _close;
        [SerializeField] RectTransform _games;
        [SerializeField] GameCardView _cardPrefab;
        [SerializeField] RuleChip[] _people;

        /// <summary>Chủ phòng vừa đổi lựa chọn.</summary>
        public event Action<NetSettings> Changed;
        public event Action CloseRequested;

        readonly List<GameCardView> _cards = new List<GameCardView>();
        MiniGameCatalogSO _catalog;
        NetSettings _s;
        int _inRoom;
        bool _locked;

        /// <summary>Số người sẽ chơi: phòng đông hơn số đã chọn thì mọi người đều được chơi.</summary>
        int People => Mathf.Max(_s.fillTo, _inRoom);

        public IReadOnlyList<GameCardView> Cards => _cards;
        public RuleChip PeopleChip(int n) => _people.First(c => c.Value == n);

        void Awake()
        {
            _close.Click += () => CloseRequested?.Invoke();
            foreach (var c in _people) c.Clicked += v => Change(s => s.fillTo = v);
        }

        /// <param name="inRoom">Số người đang có trong phòng: không chọn ít hơn được.</param>
        /// <param name="locked">Chỉ xem, không đổi được: không phải chủ phòng, hoặc đang chơi.</param>
        public void Bind(MiniGameCatalogSO catalog, NetSettings settings, int inRoom, bool locked)
        {
            if (_catalog != catalog)
            {
                _catalog = catalog;
                _games.GetComponentsInChildren(true, _cards);   // thẻ mẫu trong prefab thì dùng lại
                while (_cards.Count < catalog.Games.Count) _cards.Add(Instantiate(_cardPrefab, _games));
                for (int i = 0; i < _cards.Count; i++)
                {
                    _cards[i].gameObject.SetActive(i < catalog.Games.Count);
                    if (i >= catalog.Games.Count) continue;
                    var g = catalog.Games[i];
                    _cards[i].Bind(g, g.LoadIcon());
                    _cards[i].Clicked += () => Toggle(g);
                }
            }
            _s = Copy(settings); _inRoom = inRoom; _locked = locked;
            Refresh();
        }

        static NetSettings Copy(NetSettings s) => JsonUtility.FromJson<NetSettings>(JsonUtility.ToJson(s));

        void Toggle(MiniGameSO g)
        {
            int people = People;
            if (people < g.MinPlayers || people > g.MaxPlayers) return;
            var on = Ticked(people);
            bool ticked = on.Contains(g.Id);
            if (ticked && on.Count == 1) return;   // phải còn ít nhất một trò
            int games = ticked ? _s.games & ~(1 << g.Id) : _s.games | 1 << g.Id;
            Change(s => s.games = games);
        }

        /// <summary>
        /// Những trò đang được chọn. Ván càng chơi càng vơi người nên trò cần số người chẵn vẫn chọn được khi đang có số lẻ:
        /// màn nào số người chẵn thì nó mới ra.
        /// </summary>
        List<int> Ticked(int people)
        {
            var on = _catalog.Games.Where(g => (_s.games & 1 << g.Id) != 0 && people >= g.MinPlayers && people <= g.MaxPlayers).Select(g => g.Id).ToList();
            return on.Count > 0 ? on : PartyRules.Playable(_s.games, people).Select(g => g.Id).ToList();
        }

        void Change(Action<NetSettings> set)
        {
            if (_locked) return;
            var s = Copy(_s);
            set(s);
            _s = s;
            Refresh();   // hiện luôn cho nhanh tay, server gửi lại bản chính thức sau
            Changed?.Invoke(Copy(s));
        }

        void Refresh()
        {
            int people = People;
            var on = Ticked(people);
            for (int i = 0; i < _catalog.Games.Count; i++)
            {
                var g = _catalog.Games[i];
                _cards[i].SetState(on.Contains(g.Id), people < g.MinPlayers || people > g.MaxPlayers);
            }
            foreach (var c in _people) c.SetState(c.Value == people, _locked || c.Value < _inRoom);
        }
    }
}
