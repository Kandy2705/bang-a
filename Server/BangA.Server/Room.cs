// Một phòng chơi: phòng chờ, rồi chơi nhiều màn (Room.Party.cs). File này lo người vào ra và phần Bằng Á; Bom chuyền tay ở Room.Bomb.cs, Kéo co ở Room.Tug.cs, Đèn xanh đèn đỏ ở Room.Light.cs, Thò thụt ở Room.Peek.cs.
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
            public long ReactAt;       // lần thả cảm xúc gần nhất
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
            if (_seats.Count >= PartyRules.MaxPeople) { c.Send(Err("Phòng đã đủ 8 người")); return; }
            var seat = new Seat { Conn = c, Name = UniqueName(name), Character = FreeCharacter(character, null) };
            _seats.Add(seat);
            _host ??= seat;
            c.Room = this;
            c.Name = seat.Name;
            Hub.Log($"{seat.Name} vào phòng {Code} ({_seats.Count}/{PartyRules.MaxPeople})");
            _settings = Sanitize(_settings);   // thêm người thì số người chơi có thể tăng theo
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
                int at = _table.IndexOf(seatIndex);
                if (at < 0) return;   // người đang ngồi xem thì ván không đổi gì
                _bomb?.TakeOver(at, _clock.ElapsedMilliseconds);   // đang cầm bom thì bot ném thay
                // Nếu người vừa rớt đang cầm súng thì bot bắn thay.
                if (_game != null && _game.Phase == Phase.Aiming && _game.Shooter == at && _bangATurns) PlanBotShot();
            }
        }

        // ---------- Tin nhắn ----------

        public void Handle(Conn c, NetMsg m)
        {
            var seat = _seats.FirstOrDefault(s => s.Conn == c);
            if (seat == null) return;
            int me = _seats.IndexOf(seat), at = _table.IndexOf(me);   // at: chỗ trong bàn của màn này, -1 nếu đang ngồi xem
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
                    if (seat != _host || _state == RoomState.Playing) return;
                    StartParty();
                    return;
                case NetType.Pause:
                    if (_state != RoomState.Playing || at < 0 || (m.on && !InRound)) return;   // người ngồi xem không dừng được cả phòng
                    SetPaused(m.on, me);
                    return;
                case NetType.Shoot:
                    if (_paused) return;
                    if (_game == null || _game.Phase != Phase.Aiming || _game.Shooter != at || !_bangATurns) return;
                    Fire(m.target);
                    return;
                case NetType.Aa:
                    if (_paused) return;
                    if (at >= 0) OnHumanPress(at, m.ms);
                    return;
                case NetType.Throw:
                    if (!_paused && at >= 0) _bomb?.Throw(at, m.target, _clock.ElapsedMilliseconds);
                    return;
                case NetType.Shield:
                    if (!_paused && at >= 0) _bomb?.Shield(at, m.on, _clock.ElapsedMilliseconds);
                    return;
                case NetType.Run:
                    if (!_paused && at >= 0) _light?.Move(at, m.on, _lightStart + m.ms, _clock.ElapsedMilliseconds);
                    break;
                case NetType.PeekPress:
                    if (!_paused && at >= 0) _peek?.Press(at, m.turn, (PeekAct)m.stage, m.ms, _clock.ElapsedMilliseconds);
                    break;
                case NetType.TugHit:
                    if (!_paused && at >= 0) _tug?.Hit(at, m.turn, m.ms, _clock.ElapsedMilliseconds);
                    return;
                case NetType.React:
                    // chỉ người đang ngồi xem; đồng hồ phòng đứng lúc tạm dừng nên đo bằng đồng hồ máy
                    if (at >= 0 || _state != RoomState.Playing || m.stage < 0 || m.stage >= NetConst.Reactions) return;
                    if (Environment.TickCount64 - seat.ReactAt < NetConst.ReactGapMs) return;
                    seat.ReactAt = Environment.TickCount64;
                    Broadcast(new NetMsg(NetType.React) { seat = me, stage = m.stage });
                    return;
                case NetType.Again:
                    if (seat != _host || _state != RoomState.Over) return;
                    BackToLobby();
                    return;
            }
        }

        // ---------- Bằng Á ----------

        /// <summary>Đã qua màn giới thiệu và chọn người bắn đầu, súng bắn được.</summary>
        bool _bangATurns;

        void SetupBangA(NetMsg begin)
        {
            _game = Rules.CreateGame(TablePlayers(), new GameConfig { SpeedUp = _settings.speedUp, Penalty = !_settings.noPenalty }, Rng);
            _bangATurns = false;
            begin.shooter = _game.Shooter;
            After(begin.ms + NetConst.IntroMs(_table.Count, _game.Shooter) + 300, () => { _bangATurns = true; BeginTurn(); });
        }

        void BeginTurn()
        {
            _epoch++;
            Broadcast(new NetMsg(NetType.Turn) { turn = _game.Turn, shooter = _game.Shooter, scores = _game.Scores });
            // Hết 5 giây mà chưa bắn thì súng tự bắn ngẫu nhiên.
            After(_game.Cfg.AimMs, () => { if (_game.Phase == Phase.Aiming) Fire(Rules.RandomTarget(_game, Rng)); });
            if (At(_game.Shooter).Bot) PlanBotShot();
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

            for (int i = 0; i < _table.Count; i++)
            {
                if (!At(i).Bot) continue;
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
            Broadcast(new NetMsg(NetType.Result) { turn = r.Turn, shooter = r.Shooter, target = r.Target, scores = r.After, seat = r.Loser, on = r.Tie });
            if (_game.Phase == Phase.Over)
            {
                EndRound(r.Loser, r.After, NetConst.ResultMs(r.ShooterGain) + NetConst.BangAOverMs);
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
            TickTug();
            TickLight();
            TickPeek();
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
                if (t.epoch != _epoch || Humans == 0) continue;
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
            _game = null; _bomb = null; _tug = null; _light = null; _peek = null; _party = null; _table.Clear();
            _state = RoomState.Lobby;
            _settings = Sanitize(_settings);
            BroadcastRoom();
        }

        // ---------- Tiện ích ----------

        BotLevel Level => Bots.Fast;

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

        NetPlayer[] Players() => _seats.Select((s, i) => new NetPlayer { name = s.Name, character = s.Character, bot = s.Bot, connected = s.Connected, voice = s.Voice, mic = s.Mic, lost = _party != null && !_party.Alive[i] }).ToArray();

        void BroadcastRoom()
        {
            var players = Players();
            int host = _host == null ? -1 : _seats.IndexOf(_host);
            for (int i = 0; i < _seats.Count; i++)
                _seats[i].Conn?.Send(new NetMsg(NetType.Room)
                {
                    code = Code, voice = _voice, you = i, host = host, state = _state, players = players, settings = _settings,
                });
        }

        void Broadcast(NetMsg m) { foreach (var s in _seats) s.Conn?.Send(m); }

        static NetMsg Err(string s) => new(NetType.Error) { msg = s };

        NetSettings Sanitize(NetSettings s)
        {
            s ??= new NetSettings();
            int every = PartyGames.All.Aggregate(0, (a, g) => a | g.Bit), games = s.games & every;
            return new NetSettings
            {
                games = games == 0 ? every : games,
                speedUp = s.speedUp,
                noPenalty = s.noPenalty,
                fillTo = Math.Clamp(s.fillTo, PartyRules.MinPeople, PartyRules.MaxPeople),
            };
        }
    }
}
