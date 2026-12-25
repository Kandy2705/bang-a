using Game.Features.Gameplay.UI;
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
    /// Ghế: dùng thẳng số ghế của server, không xoay, giống nhau trên mọi máy. _you là ghế của bạn trong phòng;
    /// chỗ ngồi trong bàn của từng màn thì theo _table (GameplayController.Party).
    /// </summary>
    public partial class GameplayController
    {
        NetClient _net;
        OnlineUI _onlineUI;
        bool _online;          // đang trong một ván online (hoặc màn kết quả của nó)
        NetMsg _room;          // tin "room" mới nhất
        int _you;

        bool IsHost => _room != null && _room.you == _room.host;

        /* ---------- màn hình online ---------- */
        public void ShowOnline()
        {
            LeaveOnline();
            ResetTable();
            OpenOnlineUI();
            _onlineUI.ShowConnect();
            WebHost.CheckUpdate();
        }

        /// <summary>Mở màn chính / phòng chờ. Vào ván là màn này bị huỷ để trả RAM, nên lần nào mở cũng phải nối lại sự kiện.</summary>
        void OpenOnlineUI()
        {
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            _onlineUI.Bind(_settings, _config);
            _onlineUI.CreateRequested -= OnCreate; _onlineUI.CreateRequested += OnCreate;
            _onlineUI.JoinRequested -= OnJoin; _onlineUI.JoinRequested += OnJoin;
            _onlineUI.PickRequested -= OnPick; _onlineUI.PickRequested += OnPick;
            _onlineUI.StartRequested -= OnStart; _onlineUI.StartRequested += OnStart;
            _onlineUI.RulesRequested -= OpenRules; _onlineUI.RulesRequested += OpenRules;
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
            games = _settings.Games,
            speedUp = _settings.SpeedUp,
            noPenalty = _settings.NoPenalty,
            fillTo = _settings.People,
        };

        void OnCreate() => ConnectThen(new NetMsg(NetType.Create) { name = MyName, character = _settings.CharacterIndex, settings = MySettings() });
        void OnJoin(string code) => ConnectThen(new NetMsg(NetType.Join) { code = code, name = MyName, character = _settings.CharacterIndex });

        async void ConnectThen(NetMsg first)
        {
            int id = ++_attempt;
            _settings.Save();
            _onlineUI.SetBusy(true);
            Progress("Đang kết nối…");
            if (_net == null)
            {
                _net = new NetClient();
                _net.Received += OnNet;
                _net.Disconnected += OnDisconnected;
            }
            if (!_net.Connected)
            {
                var err = await _net.Connect(ServerAddress, WebHost.IsWeb ? 5000 : 1500);
                if (Gone(id)) return;
                // server miễn phí ngủ khi vắng người, gọi dậy mất tới khoảng một phút
                for (float until = Time.realtimeSinceStartup + 90; WebHost.IsWeb && err != null && Time.realtimeSinceStartup < until;)
                {
                    Progress("Đang gọi máy chủ dậy…");
                    await WebHost.Wait(2000);
                    if (Gone(id)) return;
                    err = await _net.Connect(ServerAddress, 15000);
                    if (Gone(id)) return;
                }
                // máy chủ là localhost mà chưa có server: tự bật server trên máy này rồi thử lại
                if (err != null && LocalServer.IsLocal(_settings.ServerAddress))
                {
                    Progress("Đang bật server…");
                    var startErr = LocalServer.Start();
                    if (startErr != null) err = startErr;
                    else
                        for (int k = 0; k < 8 && err != null; k++)
                        {
                            await WebHost.Wait(700);
                            if (Gone(id)) return;
                            err = await _net.Connect(_settings.ServerAddress, 1500);
                            if (Gone(id)) return;
                        }
                }
                if (Gone(id)) return;
                if (err != null)
                {
                    Failed(WebHost.IsWeb ? "Chưa vào được máy chủ, thử lại sau ít phút nhé" : Esc(err));
                    return;
                }
            }
            // server trên máy này là bản cũ (chưa có tạm dừng...): tắt đi, bật bản mới
            if (LocalServer.IsLocal(_settings.ServerAddress) && !_checkedLocal)
            {
                _pongVersion = -1;
                _net.Send(new NetMsg(NetType.Ping));
                for (int k = 0; k < 30 && _pongVersion < 0; k++) { await WebHost.Wait(50); if (Gone(id)) return; }
                if (_pongVersion < NetConst.Protocol)
                {
                    Progress("Đang bật server…");
                    _net.Close();
                    LocalServer.KillAll();
                    await WebHost.Wait(600);
                    if (Gone(id)) return;
                    var startErr = LocalServer.Start();
                    string err = startErr ?? "x";
                    for (int k = 0; k < 8 && startErr == null && err != null; k++)
                    {
                        await WebHost.Wait(700);
                        if (Gone(id)) return;
                        err = await _net.Connect(_settings.ServerAddress, 1500);
                        if (Gone(id)) return;
                    }
                    if (err != null)
                    {
                        Failed(Esc(startErr ?? err));
                        return;
                    }
                }
                _checkedLocal = true;
            }
            if (WebHost.IsWeb && !await SameVersion(id)) return;
            _net.Send(first);
        }

        int _attempt;

        /// <summary>Lần kết nối này đã bị bỏ (người chơi bấm về màn chính, hoặc đã thoát game).</summary>
        bool Gone(int id) => this == null || id != _attempt;

        /// <summary>Đang nối dở thì bỏ luôn, nếu không lát nữa nối được lại tự vào phòng.</summary>
        void StopConnecting()
        {
            _attempt++;
            _net?.Dispose();
            _net = null;
            _onlineUI.SetBusy(false);
            _onlineUI.Status("");
        }

        string ServerAddress => WebHost.IsWeb ? WebHost.ServerUrl : _settings.ServerAddress;

        /// <summary>Bản web: trang đang mở mà khác phiên bản với server thì nạp lại trang để lấy bản mới.</summary>
        async System.Threading.Tasks.Task<bool> SameVersion(int id)
        {
            _pongVersion = -1;
            _net.Send(new NetMsg(NetType.Ping));
            for (int k = 0; k < 100 && _pongVersion < 0; k++) { await WebHost.Wait(50); if (Gone(id)) return false; }
            if (_pongVersion == NetConst.Protocol) return true;
            _net.Close();
            if (_pongVersion >= 0 && WebHost.ReloadForUpdate()) Progress("Có bản mới, đang tải…");
            else Failed("Game đang cập nhật, thử lại sau ít phút nhé");
            return false;
        }

        /* ---------- báo đang làm gì, báo lỗi ---------- */
        MessageUI Lost => _ui.Find(EAssetUI.ConnectionLostUI) is MessageUI m && m.IsOpen ? m : null;

        /// <summary>Đang làm gì đó: ghi vào hộp mất kết nối nếu nó đang mở, không thì ghi ở màn chính.</summary>
        void Progress(string text) { if (Lost != null) Lost.Text = text; else _onlineUI.Status(text); }

        /// <summary>Không vào được: ghi ngay trong hộp đang mở (mất kết nối, nhập mã), không có hộp nào thì hiện hộp thông báo.</summary>
        void Failed(string text)
        {
            _onlineUI.SetBusy(false);
            if (Lost != null) { Lost.Text = text; Lost.SetBusy(false); return; }
            if (_onlineUI.JoinOpen) { _onlineUI.Status(text, true); return; }
            _onlineUI.Status("");
            _ui.ShowView<MessageUI>(EAssetUI.NoticeUI).Bind(text, () => _ui.Close(EAssetUI.NoticeUI));
        }

        /// <summary>Rớt khỏi phòng: hỏi thử vào lại phòng đó hay về màn chính.</summary>
        void ShowLost(string code)
        {
            var view = _ui.ShowView<MessageUI>(EAssetUI.ConnectionLostUI);
            view.Bind($"Rớt khỏi phòng {code}", () => { Lost.SetBusy(true); OnJoin(code); }, () => { StopConnecting(); _ui.Close(EAssetUI.ConnectionLostUI); });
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
            _settings.Games = s.games; _settings.People = s.fillTo;
            _settings.Save();
            _net?.Send(new NetMsg(NetType.Settings) { settings = s });
        }

        void OnStart() => _net?.Send(new NetMsg(NetType.Start));

        void OnLeaveRoom()
        {
            _net?.Send(new NetMsg(NetType.Leave));
            _room = null; _online = false;
            CloseGame();   // bấm rời đúng lúc ván đang được nạp
            CloseRules();
            VoiceChat.Exit(); _onlineUI.ShowConnect();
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
            var code = _room?.code;
            ShowOnline();
            if (string.IsNullOrEmpty(code)) Failed(Esc(why)); else ShowLost(code);
        }

        /* ---------- tin từ server ---------- */
        void OnNet(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.Room: OnRoom(m); break;
                case NetType.Error:
                    if (_onlineUI != null && _onlineUI.IsOpen) { if (_room != null) _onlineUI.Toast(Esc(m.msg)); else Failed(Esc(m.msg)); }
                    else GameToast($"<color=#e23b4c>{Esc(m.msg)}</color>", 1600);
                    break;
                case NetType.Begin: OnBegin(m); break;
                case NetType.RoundEnd: OnRoundEnd(m); break;
                case NetType.PartyEnd: OnPartyEnd(m); break;
                case NetType.React: OnReact(m); break;
                case NetType.Pong: _pongVersion = m.version; break;
                default:
                    if (!_online) break;
                    if (!_begun) _early.Enqueue(m);   // còn đang giới thiệu hoặc nạp dở: để dành, lát xử lý theo thứ tự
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
                _away = false;
                if (_online || _onlineUI == null || !_onlineUI.IsOpen)
                {
                    // vừa xong ván, chủ phòng bấm Chơi lại: về phòng chờ
                    _online = false;
                    ResetTable();
                    OpenOnlineUI();
                }
                _ui.Close(EAssetUI.ConnectionLostUI);
                _onlineUI.ShowRoom(m);
                BindRules();
                return;
            }
            if (!_online && _onlineUI != null && _onlineUI.IsOpen) { _onlineUI.ShowRoom(m); return; }   // đã về phòng chờ, những người khác chơi tiếp
            RefreshVoiceBadges();
            RefreshWinners();
            // đang chơi: báo ai rớt mạng (bot chơi thay)
            if (_online && _begun && before != null && Game != null && before.players.Length == m.players.Length)
                for (int s = 0; s < m.players.Length; s++)
                    if (before.players[s].connected && !m.players[s].connected)
                        GameToast(m.players[s].lost ? $"<b>{Esc(m.players[s].name)}</b> đã rời phòng" : $"<b>{Esc(m.players[s].name)}</b> rớt mạng, bot chơi thay", 1600);
        }

        /* ---------- về phòng chờ, tạm dừng ---------- */
        /// <summary>Về phòng chờ (vẫn giữ kết nối và phòng), đợi ván sau.</summary>
        void BackToLobby()
        {
            _online = false;
            ResetTable();
            OpenOnlineUI();
            if (_room != null) _onlineUI.ShowRoom(_room);
            else _onlineUI.ShowConnect();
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
            if (!_online || Game == null || !_begun) return;
            Game.Paused = m.on;
            Time.timeScale = m.on ? 0 : 1;
            if (m.on)
            {
                ShowPause(m.seat == _you ? "Bạn đã dừng game, cả phòng đang chờ" : $"<color=#FFE14D>{Esc(m.name)}</color> đã dừng game");
            }
            else
            {
                _ui.Close(EAssetUI.PauseUI);
                if (m.seat != _you) GameToast($"<b>{Esc(m.name)}</b> cho chơi tiếp", 1200);
            }
        }

        void LeaveToLobby() { if (!_ctx.Watching) RequestPause(false); _away = true; BackToLobby(); }

        /// <summary>Đang chơi mà thoát thì hỏi lại; đang ngồi xem thì thoát luôn.</summary>
        void ExitRoom()
        {
            if (_ctx.Watching) { ShowOnline(); return; }
            _ui.ShowView<MessageUI>(EAssetUI.LeaveRoomUI).Bind(null, () => { RequestPause(false); ShowOnline(); }, () => _ui.Close(EAssetUI.LeaveRoomUI));
        }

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
            if (_onlineUI != null && _onlineUI.IsOpen) _onlineUI.Toast(text);
            else GameToast(text, 2200);
        }

        NetPlayer Seat(int seat) => _room != null && seat >= 0 && seat < _room.players.Length ? _room.players[seat] : null;

        void RefreshVoiceBadges()
        {
            if (!_online || Game == null || !_begun || _room == null) return;
            Game.SetVoices(at => { var p = AtTable(at); return p == null ? ("", false) : (p.voice, p.mic); });
        }

        /// <summary>Người ngồi chỗ này trong bàn của màn đang chơi.</summary>
        NetPlayer AtTable(int at) => at >= 0 && at < _table.Length ? Seat(_table[at]) : null;

        void OnLobbyRow(int seat) => ToggleMutePlayer(Seat(seat));
        void OnPlayerRow(int at) { if (_online) ToggleMutePlayer(AtTable(at)); }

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
