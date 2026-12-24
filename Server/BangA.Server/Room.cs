// Một phòng chơi: phòng chờ (3–8 ghế), rồi chạy ván bằng đúng Rules/Bots của bản bot.
// Server là trọng tài: nhận "shoot" và "aa" từ người chơi, tự lên lịch cho bot,
// đóng cửa sổ Á, tính điểm rồi gửi kết quả cho mọi người.
// Mọi hàm ở đây chạy dưới khoá Hub.Gate (tin nhắn tới hoặc hẹn giờ đều khoá trước khi gọi).
using System.Diagnostics;
using Game.Features.Gameplay.Core;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public partial class Room
    {
        class Seat
        {
            public Conn Conn;          // null nếu là bot (hoặc người đã rớt mạng, giờ bot chơi thay)
            public string Name;
            public int Character;
            public bool Bot;
            public string Voice = "";  // mã trong kênh nói
            public bool Mic;
            public bool Connected => Conn != null;
        }

        public readonly string Code;
        /// <summary>Tên kênh nói: dài và ngẫu nhiên, vì mã 4 ký tự có thể trùng giữa hai máy chủ.</summary>
        readonly string _voice = "banga-" + Guid.NewGuid().ToString("N");
        readonly Action<Room> _onEmpty;
        readonly List<Seat> _seats = new();
        readonly Random _rnd = new();
        NetSettings _settings;
        string _state = RoomState.Lobby;
        Seat _host;

        GameState _game;
        int _epoch;                    // tăng mỗi khi đổi pha, hẹn giờ cũ tự bỏ qua
        readonly Stopwatch _clock = new();   // đồng hồ của ván: dừng lại khi tạm dừng
        readonly List<(long at, int epoch, Action act)> _timers = new();
        bool _paused;
        long _bangAt;
        const int MaxLagMs = 600;

        public Room(string code, NetSettings settings, Action<Room> onEmpty)
        {
            Code = code;
            _onEmpty = onEmpty;
            _settings = Sanitize(settings);
        }

        double Rng() => _rnd.NextDouble();
        public bool InGame => _state == RoomState.Playing;
        int Humans => _seats.Count(s => s.Connected);

        // ---------- Vào / ra ----------

        public void Join(Conn c, string name, int character)
        {
            if (_state != RoomState.Lobby) { c.Send(Err("Phòng đang chơi, đợi ván sau nhé")); return; }
            if (_seats.Count >= NetConst.MaxPlayers) { c.Send(Err("Phòng đã đủ 8 người")); return; }
            var seat = new Seat { Conn = c, Name = UniqueName(name), Character = FreeCharacter(character, null) };
            _seats.Add(seat);
            _host ??= seat;
            c.Room = this;
            c.Name = seat.Name;
            Hub.Log($"{seat.Name} vào phòng {Code} ({_seats.Count}/{NetConst.MaxPlayers})");
            BroadcastRoom();
        }

        public void Remove(Conn c)
        {
            var seat = _seats.FirstOrDefault(s => s.Conn == c);
            if (seat == null) return;
            Hub.Log($"{seat.Name} rời phòng {Code}");
            int seatIndex = _seats.IndexOf(seat);
            if (_state == RoomState.Lobby) _seats.Remove(seat);
            else { seat.Conn = null; seat.Bot = true; seat.Voice = ""; seat.Mic = false; }   // đang chơi: bot ngồi thay cho ván không vỡ

            if (Humans == 0) { _epoch++; _timers.Clear(); _onEmpty(this); return; }
            if (_host == seat || _host?.Connected != true) _host = _seats.First(s => s.Connected);
            if (_state == RoomState.Lobby) BroadcastRoom();
            else
            {
                BroadcastRoom();
                if (_paused) SetPaused(false, seatIndex);   // người rớt mạng không để cả phòng đứng chờ
                _bomb?.TakeOver(seatIndex, _clock.ElapsedMilliseconds);   // đang cầm bom thì bot ném thay
                // Nếu người vừa rớt đang cầm súng thì bot bắn thay.
                if (_game != null && _game.Phase == Phase.Aiming && _game.Shooter == _seats.IndexOf(seat)) PlanBotShot();
            }
        }

        // ---------- Tin nhắn ----------

        public void Handle(Conn c, NetMsg m)
        {
            var seat = _seats.FirstOrDefault(s => s.Conn == c);
            if (seat == null) return;
            int me = _seats.IndexOf(seat);
            switch (m.t)
            {
                case NetType.Pick:
                    if (_state != RoomState.Lobby) return;
                    if (m.character < 0 || m.character >= NetConst.CharacterNames.Length) return;
                    if (_seats.Any(s => s != seat && s.Character == m.character)) { c.Send(Err("Nhân vật này có người chọn rồi")); return; }
                    seat.Character = m.character;
                    BroadcastRoom();
                    return;
                case NetType.Voice:
                    {
                        var id = m.voice ?? "";
                        if (id.Length > 128 || (seat.Voice == id && seat.Mic == m.on)) return;
                        seat.Voice = id; seat.Mic = m.on;
                        BroadcastRoom();
                        return;
                    }
                case NetType.Settings:
                    if (seat != _host || _state != RoomState.Lobby || m.settings == null) return;
                    _settings = Sanitize(m.settings);
                    BroadcastRoom();
                    return;
                case NetType.Start:
                    if (seat != _host || _state != RoomState.Lobby) return;
                    StartGame();
                    return;
                case NetType.Pause:
                    if (_state != RoomState.Playing) return;
                    SetPaused(m.on, me);
                    return;
                case NetType.Shoot:
                    if (_paused) return;
                    if (_game == null || _game.Phase != Phase.Aiming || _game.Shooter != me) return;
                    Fire(m.target);
                    return;
                case NetType.Aa:
                    if (_paused) return;
                    OnHumanPress(me, m.ms);
                    return;
                case NetType.Throw:
                    if (!_paused) _bomb?.Throw(me, m.target, _clock.ElapsedMilliseconds);
                    return;
                case NetType.Again:
                    if (seat != _host || _state != RoomState.Over) return;
                    BackToLobby();
                    return;
            }
        }

        // ---------- Ván chơi ----------

        void StartGame()
        {
            int want = Math.Clamp(Math.Max(_settings.fillTo, NetConst.MinPlayers), NetConst.MinPlayers, NetConst.MaxPlayers);
            while (_seats.Count < want)
            {
                int ch = FreeCharacter(_rnd.Next(NetConst.CharacterNames.Length), null);
                _seats.Add(new Seat { Bot = true, Character = ch, Name = UniqueName(NetConst.CharacterNames[ch]) });
            }
            // Xáo chỗ ngồi để bot không luôn ngồi cuối.
            var order = _seats.OrderBy(_ => _rnd.Next()).ToList();
            _seats.Clear();
            _seats.AddRange(order);

            if (_settings.game == NetGame.BombPass) { StartBomb(); return; }

            var cfg = new GameConfig { WinScore = _settings.winScore, SpeedUp = _settings.speedUp, Penalty = !_settings.noPenalty };
            _game = Rules.CreateGame(_seats.Select((s, i) => new PlayerInfo(i.ToString(), s.Name)).ToList(), cfg, Rng);
            _state = RoomState.Playing;
            _epoch++;
            Hub.Log($"Phòng {Code} bắt đầu: {_seats.Count} ghế, {_seats.Count(s => s.Bot)} bot");

            BroadcastRoom();
            Broadcast(new NetMsg(NetType.Begin) { players = Players(), settings = _settings, shooter = _game.Shooter, turn = _game.Turn });
            After(NetConst.IntroMs(_seats.Count, _game.Shooter) + 300, BeginTurn);
        }

        void BeginTurn()
        {
            _epoch++;
            Broadcast(new NetMsg(NetType.Turn) { turn = _game.Turn, shooter = _game.Shooter, scores = _game.Scores });
            // Hết 5 giây mà chưa bắn thì súng tự bắn ngẫu nhiên.
            After(_game.Cfg.AimMs, () => { if (_game.Phase == Phase.Aiming) Fire(Rules.RandomTarget(_game, Rng)); });
            if (_seats[_game.Shooter].Bot) PlanBotShot();
        }

        void PlanBotShot()
        {
            var plan = Bots.PlanShot(_game, Level, Rng);
            if (plan.DelayMs < 0) return;   // câu giờ, để hẹn giờ 5 giây bắn
            int shooter = _game.Shooter;
            After(plan.DelayMs, () => { if (_game.Phase == Phase.Aiming && _game.Shooter == shooter) Fire(plan.Target); });
        }

        void Fire(int target)
        {
            if (!Rules.Shoot(_game, target)) return;
            _epoch++;
            _bangAt = _clock.ElapsedMilliseconds;
            Broadcast(new NetMsg(NetType.Bang) { turn = _game.Turn, shooter = _game.Shooter, target = target, windowMs = _game.WindowMs });

            for (int i = 0; i < _seats.Count; i++)
            {
                if (!_seats[i].Bot) continue;
                int seat = i, at = Bots.PlanReaction(_game, i, Level, Rng);
                if (at >= 0 && at <= _game.WindowMs) After(at, () => Press(seat, at));
            }
            After(_game.WindowMs + NetConst.GraceMs, ResolveTurn);
        }

        void OnHumanPress(int seat, int clientMs)
        {
            if (_game == null || _game.Phase != Phase.Window) return;
            int elapsed = (int)(_clock.ElapsedMilliseconds - _bangAt);
            if (elapsed > _game.WindowMs + NetConst.GraceMs) return;
            // Máy khách tự đo từ lúc nhận BANG nên không bị thiệt vì mạng chậm.
            // Không tin quá: không sớm hơn thực tế, và chỉ bù trễ mạng tối đa MaxLagMs.
            int ms = Math.Clamp(clientMs, Math.Max(0, elapsed - MaxLagMs), elapsed);
            Press(seat, ms);
        }

        void Press(int seat, int ms)
        {
            if (Rules.PressA(_game, seat, ms) == null) return;
            Broadcast(new NetMsg(NetType.Press) { turn = _game.Turn, seat = seat, ms = ms });
        }

        void ResolveTurn()
        {
            var r = Rules.Resolve(_game);
            if (r == null) return;
            _epoch++;
            Broadcast(new NetMsg(NetType.Result) { turn = r.Turn, shooter = r.Shooter, target = r.Target, scores = r.After, winner = r.Winner });
            if (_game.Phase == Phase.Over)
            {
                _state = RoomState.Over;
                Hub.Log($"Phòng {Code}: {_seats[r.Winner].Name} thắng");
                BroadcastRoom();
                return;
            }
            After(NetConst.ResultMs(r.ShooterGain), () => { if (Rules.NextTurn(_game)) BeginTurn(); });
        }

        void SetPaused(bool on, int by)
        {
            if (_paused == on) return;
            _paused = on;
            if (on) _clock.Stop(); else _clock.Start();
            Hub.Log($"Phòng {Code}: {(on ? "tạm dừng" : "chơi tiếp")} ({_seats[by].Name})");
            Broadcast(new NetMsg(NetType.Pause) { on = on, seat = by, name = _seats[by].Name });
        }

        /// <summary>Hub gọi đều đặn (dưới khoá Gate): chạy các hẹn giờ đã tới hạn. Tạm dừng thì đồng hồ đứng yên.</summary>
        public void Tick()
        {
            if (_paused) return;
            TickBomb();
            if (_timers.Count == 0) return;
            long now = _clock.ElapsedMilliseconds;
            for (int guard = 0; guard < 64; guard++)
            {
                int best = -1;
                for (int i = 0; i < _timers.Count; i++)
                    if (_timers[i].at <= now && (best < 0 || _timers[i].at < _timers[best].at)) best = i;
                if (best < 0) return;
                var t = _timers[best];
                _timers.RemoveAt(best);
                if (t.epoch != _epoch || _game == null || Humans == 0) continue;
                try { t.act(); } catch (Exception e) { Hub.Log($"Lỗi phòng {Code}: {e}"); }
                if (_paused) return;
            }
        }

        void BackToLobby()
        {
            _epoch++;
            _timers.Clear();
            _paused = false; _clock.Start();
            _seats.RemoveAll(s => !s.Connected);
            _game = null; _bomb = null;
            _state = RoomState.Lobby;
            BroadcastRoom();
        }

        // ---------- Tiện ích ----------

        BotLevel Level => Bots.Levels[Math.Clamp(_settings.level, 0, Bots.Levels.Count - 1)];

        /// <summary>Hẹn giờ; bị huỷ nếu pha đã đổi (epoch khác) hoặc phòng đã đóng.</summary>
        void After(int ms, Action act)
        {
            if (!_clock.IsRunning && !_paused) _clock.Start();
            _timers.RemoveAll(t => t.epoch != _epoch);
            _timers.Add((_clock.ElapsedMilliseconds + Math.Max(0, ms), _epoch, act));
        }

        int FreeCharacter(int wanted, Seat except)
        {
            bool Taken(int ch) => _seats.Any(s => s != except && s.Character == ch);
            int n = NetConst.CharacterNames.Length;
            if (wanted >= 0 && wanted < n && !Taken(wanted)) return wanted;
            var free = Enumerable.Range(0, n).Where(ch => !Taken(ch)).ToList();
            return free.Count > 0 ? free[_rnd.Next(free.Count)] : 0;
        }

        string UniqueName(string name)
        {
            string n = name; int k = 2;
            while (_seats.Any(s => s.Name == n)) n = $"{name} {k++}";
            return n;
        }

        NetPlayer[] Players() => _seats.Select(s => new NetPlayer { name = s.Name, character = s.Character, bot = s.Bot, connected = s.Connected, voice = s.Voice, mic = s.Mic }).ToArray();

        void BroadcastRoom()
        {
            var players = Players();
            int host = _host == null ? -1 : _seats.IndexOf(_host);
            for (int i = 0; i < _seats.Count; i++)
                _seats[i].Conn?.Send(new NetMsg(NetType.Room)
                {
                    code = Code, voice = _voice, you = i, host = host, state = _state, players = players, settings = _settings,
                    scores = _game?.Scores ?? new int[0], turn = _game?.Turn ?? 0, shooter = _game?.Shooter ?? -1,
                });
        }

        void Broadcast(NetMsg m) { foreach (var s in _seats) s.Conn?.Send(m); }

        static NetMsg Err(string s) => new(NetType.Error) { msg = s };

        static NetSettings Sanitize(NetSettings s)
        {
            s ??= new NetSettings();
            return new NetSettings
            {
                game = Math.Clamp(s.game, 0, NetGame.Names.Length - 1),
                winScore = Math.Clamp(s.winScore, 5, 50),
                speedUp = s.speedUp,
                noPenalty = s.noPenalty,
                level = Math.Clamp(s.level, 0, 2),
                fillTo = Math.Clamp(s.fillTo, NetConst.MinPlayers, NetConst.MaxPlayers),
            };
        }
    }
}
