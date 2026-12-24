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
    /// Màn hình ngoài ván, hai trang: Màn chính (SV01, kèm hộp Vào phòng SV02, Cài đặt SV03, Cách chơi SV04) và Phòng chờ (SV05).
    /// Prefab OnlineUI chỉ ghép các prefab SV01 tới SV05 lại: muốn chỉnh hình thì mở đúng prefab SV đó.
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
        [Tooltip("Ô gõ thật, trong suốt, nằm đè lên 4 ô chữ")] [SerializeField] TMP_InputField _codeInput;
        [SerializeField] TMP_Text[] _codeLetters;
        [SerializeField] Image[] _codeSlots;
        [SerializeField] ChunkyButton _joinButton;
        [SerializeField] PressArea _joinClose;
        [SerializeField] TMP_Text _joinStatus;
        [SerializeField] GameObject _settingsPopup;
        [Tooltip("Hàng nhập máy chủ, bản web không có")] [SerializeField] RectTransform _serverRow;
        [SerializeField] TMP_Text _serverLabel;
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
        [SerializeField] RectTransform _playerList;
        [SerializeField] LobbyPlayerItemView _playerItemPrefab;
        [SerializeField] RectTransform _characterRow;
        [SerializeField] RectTransform _lockSlot;
        [SerializeField] CharacterItemView _characterItemPrefab;
        [Tooltip("Nút bánh răng, mở màn Luật chơi")] [SerializeField] PressArea _hostOpenButton;
        [SerializeField] ChunkyButton _startButton;
        [Tooltip("Khung chữ thay chỗ nút Bắt đầu cho người không phải chủ phòng")] [SerializeField] GameObject _waiting;
        [SerializeField] TMP_Text _waitingText;
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _toastText;

        public event Action CreateRequested, StartRequested, LeaveRequested, RulesRequested;
        public event Action<string> JoinRequested;
        public event Action<int> PickRequested;
        /// <summary>Chạm vào một người trong danh sách phòng chờ (số ghế).</summary>
        public event Action<int> PlayerRowClicked;

        GameSettings _settings;
        GameplayConfigSO _config;
        NetMsg _room;
        bool _busy;
        readonly List<CharacterItemView> _characters = new List<CharacterItemView>();
        readonly List<LobbyPlayerItemView> _rows = new List<LobbyPlayerItemView>();

        void Awake()
        {
            _nameInput.onValueChanged.AddListener(v => { _settings.PlayerName = v.Trim(); _settings.Save(); });
            _codeInput.onValueChanged.AddListener(v => { var up = v.ToUpperInvariant(); if (up != v) _codeInput.SetTextWithoutNotify(up); JoinStatus(""); ShowCode(); });
            _codeInput.onSubmit.AddListener(_ => Join());
            _serverInput.onValueChanged.AddListener(v => { _settings.ServerAddress = v.Trim(); _settings.Save(); });
            if (WebHost.IsWeb)
            {
                // bản web luôn vào server chung: bỏ hàng nhập máy chủ, hộp thấp lại
                _serverRow.gameObject.SetActive(false);
                ((RectTransform)_serverRow.parent).sizeDelta -= new Vector2(0, _serverRow.sizeDelta.y);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            WebTextField.Attach(_nameInput); WebTextField.Attach(_codeInput, true);
#endif
            _createButton.Clicked += () => { if (!_busy) CreateRequested?.Invoke(); };
            _joinOpenButton.Clicked += () => { if (!_busy) OpenJoin(); };
            _joinButton.Clicked += Join;
            _joinClose.Click += () => Popup(_joinPopup, false);
            _settingsButton.Click += OpenSettings;
            _settingsClose.Click += () => Popup(_settingsPopup, false);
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
            _hostOpenButton.Click += () => RulesRequested?.Invoke();
            _toast.localScale = Vector3.zero;
            Popup(_joinPopup, false); Popup(_settingsPopup, false); Popup(_helpPopup, false);
        }

        void Update()
        {
            // logo lắc nhẹ ±2°, chu kỳ 2 giây
            if (_connectPanel.activeSelf) _logo.localEulerAngles = new Vector3(0, 0, 2 * Mathf.Sin(Time.unscaledTime * Mathf.PI));
            if (JoinOpen) ShowCode();
        }

        static void Popup(GameObject p, bool on)
        {
            p.SetActive(on);
            if (!on) return;
            var panel = p.transform.Find("Panel");
            Tweener.Run(200, k => panel.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .7f, 1 }, new[] { .8f, 1.04f, 1f }), null, panel, unscaled: true);
        }

        /* ---------- nhập mã phòng ---------- */
        public bool JoinOpen => _joinPopup.activeSelf;

        void OpenSettings()
        {
            if (!WebHost.IsWeb)
            {
                _serverInput.SetTextWithoutNotify(_settings.ServerAddress);
                var ips = LocalServer.LanAddresses();
                _serverLabel.text = ips.Count > 0 ? $"Máy chủ (IP máy này: {ips[0]})" : "Máy chủ";
            }
            Popup(_settingsPopup, true);
        }

        void OpenJoin()
        {
            _codeInput.SetTextWithoutNotify(""); JoinStatus("");
            Popup(_joinPopup, true);
            ShowCode();
            if (!WebHost.IsWeb) _codeInput.ActivateInputField();   // bản web phải chạm vào ô thì trình duyệt mới cho gõ
        }

        /// <summary>Chép chữ đang gõ ra 4 ô, ô sắp gõ thì sáng nhấp nháy.</summary>
        void ShowCode()
        {
            var code = _codeInput.text;
            for (int i = 0; i < _codeLetters.Length; i++)
            {
                _codeLetters[i].text = i < code.Length ? code[i].ToString() : "";
                bool next = i == code.Length && (_codeInput.isFocused || WebHost.IsWeb);
                _codeSlots[i].color = next ? Color.Lerp(Color.white, NextSlot, .5f + .5f * Mathf.Sin(Time.unscaledTime * 6)) : Color.white;
            }
        }

        static readonly Color NextSlot = new Color32(255, 205, 90, 255), Ink = new Color32(58, 37, 48, 255), Bad = new Color32(226, 59, 76, 255);

        void Join()
        {
            if (_busy) return;
            var code = _codeInput.text.Trim().ToUpperInvariant();
            if (code.Length != 4) { JoinStatus("Mã phòng có 4 ký tự", true); return; }
            JoinRequested?.Invoke(code);
        }

        public void Bind(GameSettings settings, GameplayConfigSO config)
        {
            _settings = settings; _config = config;
            if (_characters.Count == 0) BuildCharacters();
            _nameInput.SetTextWithoutNotify(settings.PlayerName);
        }

        void BuildCharacters()
        {
            _characterRow.GetComponentsInChildren(true, _characters);   // ô mẫu trong prefab thì dùng lại
            while (_characters.Count < _config.Characters.Count) _characters.Add(Instantiate(_characterItemPrefab, _characterRow));
            for (int i = 0; i < _characters.Count; i++)
            {
                int v = i;
                var item = _characters[i];
                item.gameObject.SetActive(i < _config.Characters.Count);
                if (i >= _config.Characters.Count) continue;
                item.name = "Character " + _config.Characters[i].Id;
                item.Bind(_config.Characters[i]);
                item.Clicked += () => PickRequested?.Invoke(v);
            }
            if (_lockSlot != null) _lockSlot.SetAsLastSibling();
        }

        public void Toast(string s)
        {
            _toastText.text = s;
            _toast.gameObject.SetActive(true);
            var room = ((RectTransform)_toast.parent).rect.width;
            _toast.sizeDelta = new Vector2(Mathf.Clamp(_toastText.GetPreferredValues(s).x + 110, 420, room - 80), _toast.sizeDelta.y);
            Tweener.Run(s.Length > 20 ? 2400 : 1300, k => _toast.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .12f, .2f, .85f, 1 }, new[] { 0, 1.1f, 1, 1, 0f }), null, _toast, unscaled: true);
        }

        /* ---------- màn chính ---------- */
        public void ShowConnect()
        {
            _room = null;
            _connectPanel.SetActive(true);
            _lobbyPanel.SetActive(false);
            SetBusy(false);
            Status("");
        }

        public void SetBusy(bool on)
        {
            _busy = on;
            _createButton.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white);
            _joinOpenButton.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white);
            _joinButton.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white);
        }

        /// <summary>Dòng báo đang kết nối, hoặc lỗi khi đang mở hộp nhập mã (lỗi ở màn chính thì hiện hộp thông báo riêng).</summary>
        public void Status(string rich, bool error = false)
        {
            _status.text = JoinOpen ? "" : rich;
            JoinStatus(rich, error);
        }

        void JoinStatus(string rich, bool error = false)
        {
            _joinStatus.gameObject.SetActive(!string.IsNullOrEmpty(rich));
            _joinStatus.text = rich;
            _joinStatus.color = error ? Bad : Ink;
        }

        /* ---------- phòng chờ ---------- */
        public void ShowRoom(NetMsg room)
        {
            _room = room;
            _connectPanel.SetActive(false);
            Popup(_joinPopup, false); Popup(_settingsPopup, false); Popup(_helpPopup, false);
            _lobbyPanel.SetActive(true);
            bool host = room.you == room.host;
            int n = room.players.Length;

            _codeLabel.text = $"Phòng: {room.code}";
            _hostCrown.SetActive(host);
            _playersLabel.text = $"{n} / {PartyRules.MaxPeople}";
            if (_rows.Count == 0)
            {
                _playerList.GetComponentsInChildren(true, _rows);   // dòng mẫu trong prefab thì dùng lại
                while (_rows.Count < PartyRules.MaxPeople) _rows.Add(Instantiate(_playerItemPrefab, _playerList));
                for (int i = 0; i < _rows.Count; i++) { int seat = i; _rows[i].Clicked += () => PlayerRowClicked?.Invoke(seat); }
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                var p = room.players[i];
                _rows[i].Bind(p.name, _config.Character(p.character), p.bot, i == room.host);
                _rows[i].SetDivider(i > 0);
                _rows[i].SetVoice(p.voice, p.mic);
            }

            var taken = new HashSet<int>();
            for (int i = 0; i < n; i++) if (i != room.you) taken.Add(room.players[i].character);
            int mine = room.you >= 0 && room.you < n ? room.players[room.you].character : -1;
            for (int i = 0; i < _characters.Count; i++)
            {
                _characters[i].Select(i == mine);
                _characters[i].SetTaken(taken.Contains(i));
            }

            bool playing = room.state == RoomState.Playing;
            _startButton.gameObject.SetActive(host && !playing);
            _waiting.SetActive(!_startButton.gameObject.activeSelf);
            _waitingText.text = playing ? "Phòng đang chơi…" : "Chờ chủ phòng…";
        }
    }
}
