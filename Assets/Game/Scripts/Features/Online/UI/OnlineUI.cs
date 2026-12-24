using System;
using System.Collections.Generic;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Features.Gameplay.Data;
using Game.Features.Gameplay.UI;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Online.UI
{
    /// <summary>
    /// Màn hình online, hai trang:
    /// Màn chính (logo, tên, Tạo phòng, Vào phòng → popup nhập mã, cài đặt máy chủ, trợ giúp) và
    /// Phòng chờ (mã phòng, số người, chọn nhân vật, danh sách người chơi, luật của chủ phòng, Bắt đầu).
    /// </summary>
    public class OnlineUI : BaseUI
    {
        [Header("Màn chính")]
        [SerializeField] GameObject _connectPanel;
        [SerializeField] RectTransform _logo;
        [SerializeField] TMP_InputField _nameInput;
        [SerializeField] ChunkyButton _createButton;
        [SerializeField] ChunkyButton _joinOpenButton;
        [SerializeField] PressArea _settingsButton;
        [SerializeField] PressArea _helpButton;
        [SerializeField] TMP_Text _status;

        [Header("Popup")]
        [SerializeField] GameObject _joinPopup;
        [SerializeField] TMP_InputField _codeInput;
        [SerializeField] ChunkyButton _joinButton;
        [SerializeField] PressArea _joinClose;
        [SerializeField] TMP_Text _joinStatus;
        [SerializeField] GameObject _settingsPopup;
        [SerializeField] TMP_InputField _serverInput;
        [SerializeField] PressArea _settingsClose;
        [SerializeField] GameObject _helpPopup;
        [SerializeField] PressArea _helpClose;

        [Header("Phòng chờ")]
        [SerializeField] GameObject _lobbyPanel;
        [SerializeField] PressArea _backButton;
        [SerializeField] TMP_Text _codeLabel;
        [SerializeField] GameObject _hostCrown;
        [SerializeField] PressArea _copyButton;
        [SerializeField] TMP_Text _playersLabel;
        [SerializeField] RectTransform _playerListPanel;
        [SerializeField] RectTransform _playerList;
        [SerializeField] LobbyPlayerItemView _playerItemPrefab;
        [SerializeField] RectTransform _characterRow;
        [SerializeField] RectTransform _lockSlot;
        [SerializeField] CharacterItemView _characterItemPrefab;
        [SerializeField] GameObject _hostPanel;
        [SerializeField] PressArea _hostOpenButton;
        [SerializeField] PressArea _hostClose;
        [SerializeField] RectTransform _gameRow;
        [SerializeField] RectTransform _fillRow;
        [SerializeField] RectTransform _levelRow;
        [SerializeField] RectTransform _winRow;
        [Tooltip("Chữ của hàng Chơi tới, ẩn cùng hàng đó khi trò không tính điểm")] [SerializeField] GameObject _winLabel;
        [SerializeField] ChunkyButton _chipPrefab;
        [SerializeField] Sprite _chipOn;
        [SerializeField] Sprite _chipOff;
        [SerializeField] ChunkyButton _startButton;
        [SerializeField] TMP_Text _lobbyStatus;
        [SerializeField] TMP_Text _serverHint;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;

        public event Action CreateRequested, StartRequested, LeaveRequested;
        public event Action<string> JoinRequested;
        public event Action<int> PickRequested;
        public event Action<NetSettings> SettingsRequested;
        /// <summary>Chạm vào một người trong danh sách phòng chờ (số ghế).</summary>
        public event Action<int> PlayerRowClicked;

        static readonly Color ChipOnText = new Color(.353f, .176f, .047f);

        GameSettings _settings;
        GameplayConfigSO _config;
        MiniGameCatalogSO _games;
        NetMsg _room;
        bool _busy;
        readonly List<CharacterItemView> _characters = new List<CharacterItemView>();
        readonly List<ChunkyButton> _gameChips = new List<ChunkyButton>(), _fillChips = new List<ChunkyButton>(), _levelChips = new List<ChunkyButton>(), _winChips = new List<ChunkyButton>();
        readonly List<LobbyPlayerItemView> _rows = new List<LobbyPlayerItemView>();

        void Awake()
        {
            _nameInput.onValueChanged.AddListener(v => { _settings.PlayerName = v.Trim(); _settings.Save(); });
            _serverInput.onValueChanged.AddListener(v => { _settings.ServerAddress = v.Trim(); _settings.Save(); });
            _codeInput.onValueChanged.AddListener(v => { var up = v.ToUpperInvariant(); if (up != v) _codeInput.SetTextWithoutNotify(up); });
            _codeInput.onSubmit.AddListener(_ => Join());
#if UNITY_WEBGL && !UNITY_EDITOR
            WebTextField.Attach(_nameInput); WebTextField.Attach(_codeInput, true);
            // bản web luôn vào server chung: bỏ phần nhập máy chủ trong Cài đặt
            _serverInput.gameObject.SetActive(false);
            foreach (var n in new[] { "Label", "Hint" }) { var o = _serverInput.transform.parent.Find(n); if (o != null) o.gameObject.SetActive(false); }
#endif
            _createButton.Clicked += () => { if (!_busy) CreateRequested?.Invoke(); };
            _joinOpenButton.Clicked += () => { if (!_busy) Popup(_joinPopup, true); };
            _joinButton.Clicked += Join;
            _joinClose.Click += () => Popup(_joinPopup, false);
            _settingsButton.Click += () => Popup(_settingsPopup, true);
            _settingsClose.Click += () => Popup(_settingsPopup, false);
            // nút Âm thanh / Nhạc nền nằm sẵn trong prefab (SettingsPopup/Panel/SoundToggles), kéo chỉnh tay được.
            if (_settingsPopup != null && _settingsPopup.transform.Find("Panel") is RectTransform panel)
            {
                SoundToggles.AddRow(panel, panel.Find("Label")?.GetComponent<TMP_Text>());   // prefab lỡ mất nút thì tạo lại
                if (WebHost.IsWeb) SoundToggles.CloseGap(panel, panel.Find("Title") as RectTransform);   // bản web không có phần nhập máy chủ
            }
            _helpButton.Click += () => Popup(_helpPopup, true);
            _helpClose.Click += () => Popup(_helpPopup, false);
            _backButton.Click += () => LeaveRequested?.Invoke();
            _copyButton.Click += () =>
            {
                if (_room == null) return;
                WebHost.Copy(_room.code);
                var icon = (RectTransform)_copyButton.transform;
                Tweener.Run(250, k => icon.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .5f, 1 }, new[] { 1, 1.3f, 1f }), null, icon);
                Toast("Đã chép mã");
            };
            _startButton.Clicked += () => StartRequested?.Invoke();
            _hostOpenButton.Click += () => Popup(_hostPanel, true);
            _hostClose.Click += () => Popup(_hostPanel, false);
            MicButton.Ensure((RectTransform)_backButton.transform, 140);
            _toast.localScale = Vector3.zero;
            Popup(_joinPopup, false); Popup(_settingsPopup, false); Popup(_helpPopup, false); Popup(_hostPanel, false);
        }

        void Update()
        {
            // logo lắc nhẹ ±2°, chu kỳ 2 giây
            if (_logo != null && _connectPanel.activeSelf) _logo.localEulerAngles = new Vector3(0, 0, 2 * Mathf.Sin(Time.unscaledTime * Mathf.PI));
        }

        static void Popup(GameObject p, bool on)
        {
            if (p == null) return;
            p.SetActive(on);
            if (!on) return;
            var panel = p.transform.childCount > 1 ? p.transform.GetChild(1) : p.transform;
            Tweener.Run(200, k => panel.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .7f, 1 }, new[] { .8f, 1.04f, 1f }), null, panel, unscaled: true);
        }

        void Join()
        {
            if (_busy) return;
            var code = _codeInput.text.Trim().ToUpperInvariant();
            if (code.Length != 4) { JoinStatus("<color=#EA4848>Mã phòng có 4 ký tự</color>"); return; }
            JoinRequested?.Invoke(code);
        }

        public void Bind(GameSettings settings, GameplayConfigSO config, MiniGameCatalogSO games)
        {
            _settings = settings; _config = config; _games = games;
            if (_characters.Count == 0) BuildChips();
            _nameInput.SetTextWithoutNotify(settings.PlayerName);
            _serverInput.SetTextWithoutNotify(settings.ServerAddress);
        }

        void BuildChips()
        {
            if (_gameRow != null) foreach (var g in _games.Games) { int v = g.Id; var chip = Chip(_gameRow, g.Title, s => s.game = v); FitLabel(chip.Label); _gameChips.Add(chip); }
            for (int n = NetConst.MinPlayers; n <= NetConst.MaxPlayers; n++) { int v = n; _fillChips.Add(Chip(_fillRow, n.ToString(), s => s.fillTo = v)); }
            for (int i = 0; i < Bots.Levels.Count; i++) { int v = i; _levelChips.Add(Chip(_levelRow, Bots.Levels[i].Label, s => s.level = v)); }
            foreach (var w in _config.WinScoreOptions) { int v = w; _winChips.Add(Chip(_winRow, w.ToString(), s => s.winScore = v)); }
            for (int i = 0; i < _config.Characters.Count; i++)
            {
                int v = i;
                var item = Instantiate(_characterItemPrefab, _characterRow);
                item.name = "Character " + _config.Characters[i].Id;
                item.Bind(_config.Characters[i]);
                item.Clicked += () => PickRequested?.Invoke(v);
                _characters.Add(item);
            }
            if (_lockSlot != null) _lockSlot.SetAsLastSibling();
        }

        ChunkyButton Chip(RectTransform row, string label, Action<NetSettings> set)
        {
            var c = Instantiate(_chipPrefab, row);
            c.name = "Chip " + label;
            c.SetText(label);
            c.Clicked += () =>
            {
                if (_room == null || _room.you != _room.host) return;
                var s = JsonUtility.FromJson<NetSettings>(JsonUtility.ToJson(_room.settings));
                set(s);
                SettingsRequested?.Invoke(s);
            };
            return c;
        }

        /// <summary>Tên trò dài thì chữ tự nhỏ lại cho vừa chip.</summary>
        static void FitLabel(TMP_Text label)
        {
            label.margin = new Vector4(20, 0, 20, 0);
            label.fontSizeMax = label.fontSize; label.fontSizeMin = 20;
            label.enableAutoSizing = true;
        }

        void Style(ChunkyButton c, bool on, bool enabled)
        {
            c.SetStyle(on ? _chipOn : _chipOff, on ? ChipOnText : Color.white);
            c.Label.alpha = enabled ? 1 : .55f;
        }

        public void Toast(string s)
        {
            _toastText.text = s;
            Tweener.Run(1300, k => _toast.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .12f, .2f, .85f, 1 }, new[] { 0, 1.1f, 1, 1, 0f }), null, _toast, unscaled: true);
        }

        /* ---------- màn chính ---------- */
        public void ShowConnect(string statusRich = "")
        {
            _room = null;
            Popup(_hostPanel, false);
            _connectPanel.SetActive(true);
            _lobbyPanel.SetActive(false);
            SetBusy(false);
            Status(statusRich);
        }

        public void SetBusy(bool on)
        {
            _busy = on;
            _createButton.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white);
            _joinOpenButton.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white);
            _joinButton.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white);
        }

        public void Status(string rich)
        {
            _status.text = rich ?? "";
            JoinStatus(rich);
        }

        void JoinStatus(string rich) { if (_joinStatus != null) _joinStatus.text = rich ?? ""; }

        /* ---------- phòng chờ ---------- */
        public void ShowRoom(NetMsg room)
        {
            _room = room;
            _connectPanel.SetActive(false);
            Popup(_joinPopup, false); Popup(_settingsPopup, false); Popup(_helpPopup, false);
            _lobbyPanel.SetActive(true);
            ServerHint("");
            bool host = room.you == room.host;
            int n = room.players.Length;

            _codeLabel.text = $"Phòng: {room.code}";
            _hostCrown.SetActive(host);
            _playersLabel.text = $"{n} / {NetConst.MaxPlayers}";
            while (_rows.Count < n)
            {
                int seat = _rows.Count;
                var row = Instantiate(_playerItemPrefab, _playerList);
                row.Clicked += () => PlayerRowClicked?.Invoke(seat);
                _rows.Add(row);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                var p = room.players[i];
                string tag = p.bot ? "Bot" : "";   // bỏ chữ "Bạn" cạnh tên mình
                _rows[i].Bind(p.name, _config.Character(p.character), tag, i == room.you, p.bot, i == room.host);
                _rows[i].SetDivider(i > 0);
                _rows[i].SetVoice(p.voice, p.mic);
            }
            AdaptiveRect.SetSize(_playerListPanel, -1, 26 * 2 + 8 + 88 * n);   // khớp BangABuilder.ListPad/ListRowH

            var taken = new HashSet<int>();
            for (int i = 0; i < n; i++) if (i != room.you) taken.Add(room.players[i].character);
            int mine = room.you >= 0 && room.you < n ? room.players[room.you].character : -1;
            for (int i = 0; i < _characters.Count; i++)
            {
                _characters[i].Select(i == mine);
                _characters[i].SetTaken(taken.Contains(i));
            }

            var s = room.settings;
            for (int i = 0; i < _gameChips.Count; i++) Style(_gameChips[i], _games.Games[i].Id == s.game, host);
            var game = _games.Find(s.game);
            bool scored = game != null && game.HasScore;   // trò không tính điểm thì ẩn hàng "Chơi tới"
            _winRow.gameObject.SetActive(scored);
            if (_winLabel != null) _winLabel.SetActive(scored);
            for (int i = 0; i < _fillChips.Count; i++) Style(_fillChips[i], i + NetConst.MinPlayers == s.fillTo, host);
            for (int i = 0; i < _levelChips.Count; i++) Style(_levelChips[i], i == s.level, host);
            for (int i = 0; i < _winChips.Count; i++) Style(_winChips[i], _config.WinScoreOptions[i] == s.winScore, host);

            _startButton.gameObject.SetActive(host);
            int bots = Mathf.Max(0, Mathf.Max(s.fillTo, NetConst.MinPlayers) - n);
            string wait = host ? (bots > 0 ? $"Sẽ thêm {bots} bot" : "Đủ người!") : "Chờ chủ phòng…";
            LobbyStatus($"<color=#FFE14D>{(game != null ? game.Title : "Trò mới")}</color> · {wait}");
        }

        public void LobbyStatus(string rich) => _lobbyStatus.text = rich ?? "";

        /// <summary>Dòng chỉ dẫn cho người chơi khác (IP của máy chạy server).</summary>
        public void ServerHint(string rich) { if (_serverHint != null) _serverHint.text = rich ?? ""; }
    }
}
