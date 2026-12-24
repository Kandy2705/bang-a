using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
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
    /// Chơi online. Server là trọng tài: nó chọn người bắn đầu, nhận lệnh bắn, chấm tiếng Á, tính điểm.
    /// Máy này chỉ chép lại các bước bằng chính Rules (Core) để hiện sàn, nhân vật và hiệu ứng,
    /// và lấy điểm của server làm chuẩn.
    ///
    /// Ghế: dùng thẳng số ghế của server, không xoay. Mỗi người có một chỗ cố định trên sàn, giống nhau trên mọi máy;
    /// ghế của bạn là Me.
    /// </summary>
    public partial class GameplayController
    {
        NetClient _net;
        OnlineUI _onlineUI;
        bool _online;          // đang trong một ván online (hoặc màn kết quả của nó)
        NetMsg _room;          // tin "room" mới nhất
        int _you, _n;
        bool _iPressed;

        /// <summary>Bản sao điểm server gửi, đủ một số cho mỗi ghế.</summary>
        int[] FromServer(int[] a)
        {
            var r = new int[_n];
            for (int i = 0; i < _n && a != null && i < a.Length; i++) r[i] = a[i];
            return r;
        }
        bool IsHost => _room != null && _room.you == _room.host;

        /* ---------- màn hình online ---------- */
        public void ShowOnline() => ShowOnline("");

        void ShowOnline(string statusRich)
        {
            LeaveOnline();
            ResetTable();
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            if (_onlineUI == null) return;
            _onlineUI.Bind(_settings, _config);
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
            _paused = false;
            Time.timeScale = 1;
            _tasks.Clear(); _turnId++; Phase = EPhase.None; State = null;
            EndBomb();
            _sfx.PlayMusic(); _sfx.Duck(false);
            _board.Clear();
            _board.gameObject.SetActive(false);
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

        void OnLeaveRoom() { _net?.Send(new NetMsg(NetType.Leave)); _room = null; VoiceChat.Exit(); _onlineUI?.ShowConnect(""); }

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
                case NetType.Turn: OnTurn(m); break;
                case NetType.Bang: OnBang(m); break;
                case NetType.Press: OnPress(m); break;
                case NetType.Result: OnResult(m); break;
                case NetType.Pause: OnPauseMsg(m); break;
                case NetType.BombRound: if (_online) _bomb?.OnRound(m.turn, m.seat, m.ms); break;
                case NetType.Throw: if (_online) _bomb?.OnThrow(m.shooter, m.target, m.ms); break;
                case NetType.BombStage: if (_online) _bomb?.OnStage(m.stage); break;
                case NetType.Boom: if (_online) _bomb?.OnBoom(m.seat, m.winner); break;
                case NetType.Pong: _pongVersion = m.version; break;
            }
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
                    _onlineUI.Bind(_settings, _config);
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
            if (_online && before != null && (State != null || _bomb != null) && before.players.Length == m.players.Length)
                for (int s = 0; s < m.players.Length; s++)
                    if (before.players[s].connected && !m.players[s].connected)
                        GameToast($"<b>{Esc(m.players[s].name)}</b> rớt mạng, bot chơi thay", 1600);
        }

        void OnBegin(NetMsg m)
        {
            _you = _room != null ? _room.you : 0;
            _n = m.players.Length;
            _online = true;
            Time.timeScale = 1;
            _tasks.Clear(); _clock = 0; _turnId++;
            _ui.CloseAll();

            _cast = new List<CharacterData>();
            var players = new List<PlayerInfo>();
            var looks = new List<(string, CharacterData, bool)>();
            for (int l = 0; l < _n; l++)
            {
                var p = m.players[l];
                var look = _config.Character(p.character);
                _cast.Add(look);
                players.Add(new PlayerInfo(l.ToString(), p.name));
                looks.Add((p.name, look, l == Me));
            }
            var st = m.settings ?? new NetSettings();
            if (st.game == NetGame.BombPass) { BeginBomb(); return; }
            State = Rules.CreateGame(players, new GameConfig { WinScore = st.winScore, SpeedUp = st.speedUp, Penalty = !st.noPenalty }, () => 0);
            State.Shooter = m.shooter;
            int bots = m.players.Count(p => p.bot);
            BuildTable(looks, $"phòng {_room?.code}");
            RefreshVoiceBadges();
            PlayIntro(null);   // server gửi "turn" khi màn chọn người bắn đầu chạy xong
        }

        void OnTurn(NetMsg m)
        {
            if (!_online || State == null) return;
            if (State.Phase == Core.Phase.Result) Rules.NextTurn(State);
            State.Phase = Core.Phase.Aiming;
            State.Turn = m.turn;
            State.Target = -1;
            State.Presses.Clear();
            int shooter = m.shooter;
            State.Shooter = shooter;
            if (m.scores != null && m.scores.Length == _n)
            {
                State.Scores = FromServer(m.scores);
                for (int i = 0; i < _n; i++) _board.SetScore(i, State.Scores[i], false);
                UpdateScoreboard();
            }
            _board.AurasOff();
            if (!_gunPassing) _board.GiveGun(shooter, false);   // chưa kịp chuyền súng thì đưa thẳng
            _playUI.Hint("");
            int tid = ShowAiming();
            if (shooter != Me)
            {
                // người khác đang ngắm: súng lắc qua lại cho sinh động
                After(350, () => { if (tid == _turnId && !_firing) _board.Aim(Rules.RandomTarget(State, Rng), 260); });
                After(1500, () => { if (tid == _turnId && !_firing) _board.Aim(Rules.RandomTarget(State, Rng), 260); });
                After(3000, () => { if (tid == _turnId && !_firing) _board.Aim(Rules.RandomTarget(State, Rng), 260); });
            }
        }

        void OnlinePick(int target)
        {
            _firing = true;
            _board.SetPickable(false, -1);
            _board.Aim(target, 180);
            _net?.Send(new NetMsg(NetType.Shoot) { target = target });
        }

        void OnBang(NetMsg m)
        {
            if (!_online || State == null) return;
            if (State.Phase != Core.Phase.Aiming) { State.Phase = Core.Phase.Aiming; State.Target = -1; }
            State.Shooter = m.shooter;
            int target = m.target;
            if (target == Rules.BlockedTarget(State)) State.PairShots = 0;   // server là chuẩn: nó đã cho bắn thì vẫn hiện
            if (!Rules.Shoot(State, target)) return;
            State.WindowMs = m.windowMs;
            _firing = true;
            _iPressed = false;
            _board.SetPickable(false, -1);
            _board.Aim(target, 120);
            ShowBang(target);
            int tid = _turnId;
            After(State.WindowMs, () => { if (tid == _turnId && Phase == EPhase.Window) _board.Timer.Label("Đang chấm…"); });
        }

        /// <summary>Bạn bấm Á: báo server ngay (kèm thời điểm đo trên máy này), hiện hiệu ứng luôn cho nhanh tay.</summary>
        void OnlinePressMe()
        {
            if (Phase != EPhase.Window || _iPressed) return;
            int ms = Mathf.RoundToInt(_clock - _bangAt);
            _iPressed = true;
            _net?.Send(new NetMsg(NetType.Aa) { ms = ms });
            if (ms > State.WindowMs) return;   // trễ rồi, server sẽ không tính
            bool correct = Rules.RoleOf(State, Me) == Role.Neighbor;
            _sfx.Aa();
            _board.Yell(Me, correct);
            _board.Aura(Me, !correct);
            if (!correct) _board.Float(Me, State.Cfg.Penalty ? "−1" : "Sai!", Red, .55f, .75f, .45f);
        }

        void OnPress(NetMsg m)
        {
            if (!_online || State == null) return;
            int i = m.seat;
            var r = Rules.PressA(State, i, m.ms);
            if (r == null || i == Me) return;   // tiếng Á của bạn đã hiện lúc bấm
            _sfx.Aa();
            _board.Yell(i, r.Value.Correct);
            _board.Aura(i, !r.Value.Correct);
            if (!r.Value.Correct) _board.Float(i, State.Cfg.Penalty ? "−1" : "Sai!", Red, .55f, .75f, .45f);
        }

        void OnResult(NetMsg m)
        {
            if (!_online || State == null || State.Phase != Core.Phase.Window) return;
            var res = Rules.Resolve(State);
            // điểm của server là chuẩn
            var after = FromServer(m.scores);
            res.After = after;
            State.Scores = (int[])after.Clone();
            int winner = m.winner;
            res.Winner = winner; State.Winner = winner;
            State.Phase = winner >= 0 ? Core.Phase.Over : Core.Phase.Result;
            ShowTurnResult(res);
        }

        /* ---------- hết ván, menu ---------- */
        void OnlineAgain()
        {
            if (IsHost) { _net?.Send(new NetMsg(NetType.Again)); return; }
            // khách: về phòng chờ, đợi chủ phòng mở ván mới
            _online = false;
            ResetTable();
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            _onlineUI.Bind(_settings, _config);
            if (_room != null) _onlineUI.ShowRoom(_room);
            _onlineUI.LobbyStatus("Đợi chủ phòng mở ván mới…");
        }

        /// <summary>Về phòng chờ (vẫn giữ kết nối và phòng), đợi ván sau.</summary>
        void BackToLobby()
        {
            _online = false;
            ResetTable();
            _onlineUI = _ui.ShowView<OnlineUI>(EAssetUI.OnlineUI);
            _onlineUI.Bind(_settings, _config);
            if (_room != null) _onlineUI.ShowRoom(_room);
            else _onlineUI.ShowConnect("");
        }

        /// <summary>Online không dừng được ván của cả phòng: chỉ mở hộp menu, ván vẫn chạy phía sau.</summary>
        /// <summary>Bấm tạm dừng / chơi tiếp: báo server, server dừng đồng hồ ván và báo cả phòng.</summary>
        void RequestPause(bool on)
        {
            if (_net == null || !_net.Connected) return;
            _net.Send(new NetMsg(NetType.Pause) { on = on });
        }

        /// <summary>Server báo cả phòng dừng hoặc chơi tiếp: mọi máy cùng đứng hình và hiện hộp tạm dừng.</summary>
        void OnPauseMsg(NetMsg m)
        {
            if (!_online || (State == null && _bomb == null)) return;
            _paused = m.on;
            Time.timeScale = m.on ? 0 : 1;
            if (m.on)
            {
                var pause = _ui.ShowView<PauseUI>(EAssetUI.PauseUI);
                pause.ResumeRequested -= Resume; pause.ResumeRequested += Resume;
                pause.MenuRequested -= LeaveToLobby; pause.MenuRequested += LeaveToLobby;
                pause.ExitRequested -= ExitRoom; pause.ExitRequested += ExitRoom;
                pause.SetHelp(_bomb != null ? PauseUI.BombHelpText : PauseUI.HelpText);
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
            if (!_online || _room == null || _room.players.Length != _n) return;
            (string, bool) Of(int seat) { var p = Seat(seat); return p == null ? ("", false) : (p.voice, p.mic); }
            if (_bomb != null) { foreach (var v in _bomb.UI.Players) { var p = Of(v.Index); v.SetVoice(p.Item1, p.Item2); } return; }
            for (int i = 0; i < _board.Players.Count && i < _n; i++) { var v = Of(i); _board.Players[i].SetVoice(v.Item1, v.Item2); }
            _playUI?.SetVoices(Of);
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
        }
    }
}
