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
    /// Màn Luật chơi (SV16): chọn trò, số người, số màn, độ khó bot. Chỉ chủ phòng đổi được, người khác mở ra xem.
    /// Trò nào không hợp số người thì khoá; số màn nhiều nhất tính bằng PartyRules, cùng luật với server.
    /// </summary>
    public class RulesUI : BaseUI
    {
        [SerializeField] PressArea _close;
        [SerializeField] RectTransform _games;
        [SerializeField] GameCardView _cardPrefab;
        [SerializeField] RuleChip[] _people;
        [SerializeField] RuleChip[] _rounds;
        [SerializeField] RuleChip[] _bots;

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
        public RuleChip RoundsChip(int n) => _rounds.First(c => c.Value == n);

        void Awake()
        {
            _close.Click += () => CloseRequested?.Invoke();
            foreach (var c in _people) c.Clicked += v => Change(s => s.fillTo = v);
            foreach (var c in _rounds) c.Clicked += v => Change(s => s.rounds = v);
            foreach (var c in _bots) c.Clicked += v => Change(s => s.level = v);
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
            int games = _s.games ^ (1 << g.Id);
            if (PartyRules.Playable(games, people).Count == 0) return;   // phải còn ít nhất một trò chơi được
            Change(s => s.games = games);
        }

        void Change(Action<NetSettings> set)
        {
            if (_locked) return;
            var s = Copy(_s);
            set(s);
            _s = s;
            PartyRules.Fix(People, ref s.games, ref s.rounds);
            Refresh();   // hiện luôn cho nhanh tay, server gửi lại bản chính thức sau
            Changed?.Invoke(Copy(s));
        }

        void Refresh()
        {
            int people = People, most = PartyRules.MaxRounds(_s.games, people);
            for (int i = 0; i < _catalog.Games.Count; i++)
            {
                var g = _catalog.Games[i];
                _cards[i].SetState((_s.games & (1 << g.Id)) != 0, people < g.MinPlayers || people > g.MaxPlayers);
            }
            foreach (var c in _people) c.SetState(c.Value == people, _locked || c.Value < _inRoom);
            foreach (var c in _rounds) c.SetState(c.Value == _s.rounds, _locked || c.Value > most);
            foreach (var c in _bots) c.SetState(c.Value == _s.level, _locked);
        }
    }
}
