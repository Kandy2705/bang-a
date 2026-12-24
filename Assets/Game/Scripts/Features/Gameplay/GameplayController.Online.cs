using System.Linq;
using Game.Features.Gameplay.UI;
using Game.Features.MiniGames;
using Game.Features.Online;
using Game.Features.Online.Shared;
using Game.Features.Online.UI;
using Game.Features.Online.Voice;
using Game.Foundation.UI;
using UnityEngine;

namespace Game.Features.Gameplay
{
    /// <summary>
    /// Phòng online: kết nối, phòng chờ, vào ván, tạm dừng, nói chuyện. Tin riêng của từng trò chuyển thẳng cho màn chơi đang mở.
    ///
    /// Ghế: dùng thẳng số ghế của server, không xoay. Mỗi người có một chỗ cố định, giống nhau trên mọi máy;
    /// ghế của bạn là Me.
    /// </summary>
    public partial class GameplayController
    {
        NetClient _net;
        OnlineUI _onlineUI;
        bool _online;          // đang trong một ván online (hoặc màn kết quả của nó)
        NetMsg _room;          // tin "room" mới nhất
        int _you, _n;

        bool IsHost => _room != null && _room.you == _room.host;

        /* ---------- màn hình online ---------- */
        public void ShowOnline() => ShowOnline("");

        void ShowOnline(string statusRich)
        {
            LeaveOnline();
            ResetTable();
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            if (_onlineUI == null) return;
            _onlineUI.Bind(_settings, _config, _games);
            _onlineUI.ShowConnect(statusRich);
            WebHost.CheckUpdate();
            _onlineUI.CreateRequested -= OnCreate; _onlineUI.CreateRequested += OnCreate;
            _onlineUI.JoinRequested -= OnJoin; _onlineUI.JoinRequested += OnJoin;
            _onlineUI.PickRequested -= OnPick; _onlineUI.PickRequested += OnPick;
            _onlineUI.SettingsRequested -= OnSettings; _onlineUI.SettingsRequested += OnSettings;
            _onlineUI.StartRequested -= OnStart; _onlineUI.StartRequested += OnStart;
            _onlineUI.LeaveRequested -= OnLeaveRoom; _onlineUI.LeaveRequested += OnLeaveRoom;
            _onlineUI.PlayerRowClicked -= OnLobbyRow; _onlineUI.PlayerRowClicked += OnLobbyRow;
        }

        void ResetTable()
        {
            CloseGame();
            _sfx.PlayMusic(); _sfx.Duck(false);
            _ui.CloseAll();
        }

        string MyName => string.IsNullOrEmpty(_settings.PlayerName) ? "Bạn" : _settings.PlayerName;

        NetSettings MySettings() => new NetSettings
        {
            game = _settings.Game,
            winScore = _settings.WinScore,
            speedUp = _settings.SpeedUp,
            noPenalty = _settings.NoPenalty,
            level = _settings.LevelIndex,
            fillTo = Mathf.Clamp(_settings.BotCount + 1, NetConst.MinPlayers, NetConst.MaxPlayers),
        };

        void OnCreate() => ConnectThen(new NetMsg(NetType.Create) { name = MyName, character = _settings.CharacterIndex, settings = MySettings() });
        void OnJoin(string code) => ConnectThen(new NetMsg(NetType.Join) { code = code, name = MyName, character = _settings.CharacterIndex });

        async void ConnectThen(NetMsg first)
        {
            _settings.Save();
            _onlineUI.SetBusy(true);
            _onlineUI.Status("Đang kết nối…");
            if (_net == null)
            {
                _net = new NetClient();
                _net.Received += OnNet;
                _net.Disconnected += OnDisconnected;
            }
            if (!_net.Connected)
            {
                var err = await _net.Connect(ServerAddress, WebHost.IsWeb ? 5000 : 1500);
                if (this == null) return;
                // server miễn phí ngủ khi vắng người, gọi dậy mất tới khoảng một phút
                for (float until = Time.realtimeSinceStartup + 90; WebHost.IsWeb && err != null && Time.realtimeSinceStartup < until;)
                {
                    _onlineUI.Status("Đang gọi máy chủ dậy, chờ chút nhé…");
                    await WebHost.Wait(2000);
                    if (this == null) return;
                    err = await _net.Connect(ServerAddress, 15000);
                    if (this == null) return;
                }
                // máy chủ là localhost mà chưa có server: tự bật server trên máy này rồi thử lại
                if (err != null && LocalServer.IsLocal(_settings.ServerAddress))
                {
                    _onlineUI.Status("Chưa có server");
                    var startErr = LocalServer.Start();
                    if (startErr != null) err = startErr;
                    else
                        for (int k = 0; k < 8 && err != null; k++)
                        {
                            await WebHost.Wait(700);
                            if (this == null) return;
                            err = await _net.Connect(_settings.ServerAddress, 1500);
                        }
                }
                if (this == null) return;
                if (err != null)
                {
                    _onlineUI.SetBusy(false);
                    _onlineUI.Status($"<color=#e23b4c>{Esc(err)}</color>\n<size=80%>{(WebHost.IsWeb ? "Thử lại sau ít phút nhé" : "Máy chủ đã chạy chưa? Xem Server/README.md")}</size>");
                    return;
                }
            }
            // server trên máy này là bản cũ (chưa có tạm dừng...): tắt đi, bật bản mới
            if (LocalServer.IsLocal(_settings.ServerAddress) && !_checkedLocal)
            {
                _pongVersion = -1;
                _net.Send(new NetMsg(NetType.Ping));
                for (int k = 0; k < 30 && _pongVersion < 0; k++) { await WebHost.Wait(50); if (this == null) return; }
                if (_pongVersion < NetConst.Protocol)
                {
                    _onlineUI.Status("Server đang là bản cũ");
                    _net.Close();
                    LocalServer.KillAll();
                    await WebHost.Wait(600);
                    var startErr = LocalServer.Start();
                    string err = startErr ?? "x";
                    for (int k = 0; k < 8 && startErr == null && err != null; k++)
                    {
                        await WebHost.Wait(700);
                        if (this == null) return;
                        err = await _net.Connect(_settings.ServerAddress, 1500);
                    }
                    if (err != null)
                    {
                        _onlineUI.SetBusy(false);
                        _onlineUI.Status($"<color=#e23b4c>{Esc(startErr ?? err)}</color>");
                        return;
                    }
                }
                _checkedLocal = true;
            }
            if (WebHost.IsWeb && !await SameVersion()) return;
            _net.Send(first);
        }

        string ServerAddress => WebHost.IsWeb ? WebHost.ServerUrl : _settings.ServerAddress;

        /// <summary>Bản web: trang đang mở mà khác phiên bản với server thì nạp lại trang để lấy bản mới.</summary>
        async System.Threading.Tasks.Task<bool> SameVersion()
        {
            _pongVersion = -1;
            _net.Send(new NetMsg(NetType.Ping));
            for (int k = 0; k < 100 && _pongVersion < 0; k++) { await WebHost.Wait(50); if (this == null) return false; }
            if (_pongVersion == NetConst.Protocol) return true;
            _net.Close();
            _onlineUI.SetBusy(false);
            bool reloading = _pongVersion >= 0 && WebHost.ReloadForUpdate();
            _onlineUI.Status(reloading ? "Có bản mới, đang tải…" : "Game đang cập nhật, thử lại sau ít phút nhé");
            return false;
        }

        int _pongVersion = -1;
        static bool _checkedLocal;

        void OnPick(int character)
        {
            _settings.CharacterIndex = character; _settings.Save();
            _net?.Send(new NetMsg(NetType.Pick) { character = character });
        }

        void OnSettings(NetSettings s)
        {
            _settings.Game = s.game; _settings.WinScore = s.winScore; _settings.LevelIndex = s.level; _settings.BotCount = Mathf.Clamp(s.fillTo - 1, 3, 7);
            _settings.Save();
            _net?.Send(new NetMsg(NetType.Settings) { settings = s });
        }

        void OnStart() => _net?.Send(new NetMsg(NetType.Start));

        void OnLeaveRoom()
        {
            _net?.Send(new NetMsg(NetType.Leave));
            _room = null; _online = false;
            CloseGame();   // bấm rời đúng lúc ván đang được nạp
            VoiceChat.Exit(); _onlineUI?.ShowConnect("");
        }

        /// <summary>Rời phòng và ngắt kết nối (về màn kết nối, hoặc trước khi vào phòng khác).</summary>
        void LeaveOnline()
        {
            _online = false;
            _room = null;
            VoiceChat.Exit();
            if (_net == null) return;
            if (_net.Connected) _net.Send(new NetMsg(NetType.Leave));
            _net.Close();
        }

        void OnDisconnected(string why)
        {
            bool inGame = _online;
            ShowOnline($"<color=#e23b4c>{Esc(why)}</color>" + (inGame ? "\n<size=80%>Ván online đã dừng.</size>" : ""));
        }

        /* ---------- tin từ server ---------- */
        void OnNet(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.Room: OnRoom(m); break;
                case NetType.Error:
                    if (_onlineUI != null && _onlineUI.IsOpen) { _onlineUI.SetBusy(false); _onlineUI.Status($"<color=#e23b4c>{Esc(m.msg)}</color>"); _onlineUI.LobbyStatus($"<color=#e23b4c>{Esc(m.msg)}</color>"); }
                    else GameToast($"<color=#e23b4c>{Esc(m.msg)}</color>", 1600);
                    break;
                case NetType.Begin: OnBegin(m); break;
                case NetType.Pong: _pongVersion = m.version; break;
                default:
                    if (!_online) break;
                    if (_loader.Loading) _early.Enqueue(m);   // màn chơi chưa nạp xong: để dành, lát xử lý theo thứ tự
                    else OnGameMessage(m);
                    break;
            }
        }

        void OnGameMessage(NetMsg m)
        {
            if (m.t == NetType.Pause) OnPauseMsg(m);
            else if (Game != null) Game.OnMessage(m);
        }

        void OnRoom(NetMsg m)
        {
            var before = _room;
            _room = m;
            VoiceChat.Enter(m.voice);
            SendVoice();
            if (m.state == RoomState.Lobby)
            {
                if (_online || _onlineUI == null || !_onlineUI.IsOpen)
                {
                    // vừa xong ván, chủ phòng bấm Chơi lại: về phòng chờ
                    _online = false;
                    ResetTable();
                    _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
                    _onlineUI.Bind(_settings, _config, _games);
                }
                _onlineUI.ShowRoom(m);
                if (LocalServer.IsLocal(_settings.ServerAddress))
                {
                    var ips = LocalServer.LanAddresses();
                    if (ips.Count > 0) _onlineUI.ServerHint($"Máy khác nhập server <color=#e23b4c>{ips[0]}</color>");
                }
                return;
            }
            RefreshVoiceBadges();
            // đang chơi: báo ai rớt mạng (bot chơi thay)
            if (_online && before != null && Game != null && before.players.Length == m.players.Length)
                for (int s = 0; s < m.players.Length; s++)
                    if (before.players[s].connected && !m.players[s].connected)
                        GameToast($"<b>{Esc(m.players[s].name)}</b> rớt mạng, bot chơi thay", 1600);
        }

        /// <summary>Ván bắt đầu: nạp màn chơi của trò chủ phòng chọn, phòng chờ vẫn hiện cho tới khi nạp xong.</summary>
        void OnBegin(NetMsg m)
        {
            _you = _room != null ? _room.you : 0;
            _n = m.players.Length;
            _online = true;
            CloseGame();
            var settings = m.settings ?? new NetSettings();
            var info = _games.Find(settings.game);
            if (info == null) { BackToLobby(); _onlineUI.LobbyStatus("<color=#e23b4c>Bản game này chưa có trò đó, cập nhật rồi vào lại nhé</color>"); return; }
            if (_onlineUI != null && _onlineUI.IsOpen) _onlineUI.LobbyStatus($"Đang vào <color=#FFE14D>{info.Title}</color>…");
            OpenGame(new MiniGameContext
            {
                Info = info, Sfx = _sfx, Me = Me, RoomText = $"phòng {_room?.code}", Settings = settings, Begin = m,
                Players = m.players.Select(p => new MiniGamePlayer { Name = p.name, Look = _config.Character(p.character) }).ToList(),
                Send = msg => _net?.Send(msg),
            });
        }

        /* ---------- hết ván, menu ---------- */
        void OnlineAgain()
        {
            if (IsHost) { _net?.Send(new NetMsg(NetType.Again)); return; }
            // khách: về phòng chờ, đợi chủ phòng mở ván mới
            _online = false;
            ResetTable();
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            _onlineUI.Bind(_settings, _config, _games);
            if (_room != null) _onlineUI.ShowRoom(_room);
            _onlineUI.LobbyStatus("Đợi chủ phòng mở ván mới…");
        }

        /// <summary>Về phòng chờ (vẫn giữ kết nối và phòng), đợi ván sau.</summary>
        void BackToLobby()
        {
            _online = false;
            ResetTable();
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            _onlineUI.Bind(_settings, _config, _games);
            if (_room != null) _onlineUI.ShowRoom(_room);
            else _onlineUI.ShowConnect("");
        }

        /// <summary>Bấm tạm dừng / chơi tiếp: báo server, server dừng đồng hồ ván và báo cả phòng.</summary>
        void RequestPause(bool on)
        {
            if (_net == null || !_net.Connected) return;
            _net.Send(new NetMsg(NetType.Pause) { on = on });
        }

        /// <summary>Server báo cả phòng dừng hoặc chơi tiếp: mọi máy cùng đứng hình và hiện hộp tạm dừng.</summary>
        void OnPauseMsg(NetMsg m)
        {
            if (!_online || Game == null) return;
            Game.Paused = m.on;
            Time.timeScale = m.on ? 0 : 1;
            if (m.on)
            {
                var pause = _ui.ShowView<PauseUI>(EAssetUI.PauseUI);
                pause.ResumeRequested -= Resume; pause.ResumeRequested += Resume;
                pause.MenuRequested -= LeaveToLobby; pause.MenuRequested += LeaveToLobby;
                pause.ExitRequested -= ExitRoom; pause.ExitRequested += ExitRoom;
                pause.SetHelp(_ctx.Info.Help);
                int by = m.seat;
                pause.SetWho(by == Me ? "Bạn đã dừng game, cả phòng đang chờ" : $"<color=#FFE14D>{Esc(m.name)}</color> đã dừng game");
            }
            else
            {
                _ui.Close(EAssetUI.PauseUI);
                int by = m.seat;
                if (by != Me) GameToast($"<b>{Esc(m.name)}</b> cho chơi tiếp", 1200);
            }
        }

        void LeaveToLobby() { RequestPause(false); BackToLobby(); }
        void ExitRoom() { RequestPause(false); ShowOnline(); }

        /* ---------- nói chuyện trong phòng ---------- */
        void BindVoice()
        {
            VoiceChat.Changed -= SendVoice; VoiceChat.Changed += SendVoice;
            VoiceChat.Notice -= OnVoiceNotice; VoiceChat.Notice += OnVoiceNotice;
        }

        /// <summary>Báo server mã kênh nói và mic của mình khi khác với điều server đang biết.</summary>
        void SendVoice()
        {
            if (_room == null || _net == null || !_net.Connected || VoiceChat.State != EVoiceState.Ready) return;
            if (_room.you < 0 || _room.you >= _room.players.Length) return;
            var mine = _room.players[_room.you];
            if (mine.voice == VoiceChat.MyId && mine.mic == VoiceChat.MicOn) return;
            _net.Send(new NetMsg(NetType.Voice) { voice = VoiceChat.MyId, on = VoiceChat.MicOn });
        }

        void OnVoiceNotice(string text)
        {
            if (_onlineUI != null && _onlineUI.IsOpen) _onlineUI.LobbyStatus(text);
            else GameToast(text, 2200);
        }

        NetPlayer Seat(int seat) => _room != null && seat >= 0 && seat < _room.players.Length ? _room.players[seat] : null;

        void RefreshVoiceBadges()
        {
            if (!_online || Game == null || _room == null || _room.players.Length != _n) return;
            Game.SetVoices(seat => { var p = Seat(seat); return p == null ? ("", false) : (p.voice, p.mic); });
        }

        void OnLobbyRow(int seat) => ToggleMutePlayer(Seat(seat));
        void OnPlayerRow(int seat) { if (_online) ToggleMutePlayer(Seat(seat)); }

        /// <summary>Tắt/mở tiếng một người, chỉ trên máy này.</summary>
        void ToggleMutePlayer(NetPlayer p)
        {
            if (p == null || string.IsNullOrEmpty(p.voice) || p.voice == VoiceChat.MyId) return;
            OnVoiceNotice(VoiceChat.ToggleMute(p.voice) ? $"Đã tắt tiếng {Esc(p.name)}" : $"Đã mở tiếng {Esc(p.name)}");
        }

        void OnDestroy()
        {
            VoiceChat.Changed -= SendVoice;
            VoiceChat.Notice -= OnVoiceNotice;
            VoiceChat.Exit();
            _net?.Close();
            _loader?.Close(false);
        }
    }
}
