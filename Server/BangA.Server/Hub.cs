// Quản lý kết nối và phòng. Mọi thay đổi trạng thái chạy dưới một khoá chung (Gate)
// nên phòng không bị hai luồng sửa cùng lúc; gửi tin đi qua hàng đợi riêng của từng kết nối.
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Game.Features.Online.Shared;

namespace BangA.Server
{
    public static class Json
    {
        public static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, PropertyNamingPolicy = null };
        public static string Write(NetMsg m) => JsonSerializer.Serialize(m, Opt);
        public static NetMsg Read(string s) { try { return JsonSerializer.Deserialize<NetMsg>(s, Opt); } catch { return null; } }
    }

    /// <summary>Một người đang kết nối.</summary>
    public class Conn
    {
        readonly Channel<string> _out = Channel.CreateUnbounded<string>();
        public Room Room;
        public string Name = "Bạn";

        public void Send(NetMsg m) => _out.Writer.TryWrite(Json.Write(m));
        public void Close() => _out.Writer.TryComplete();

        public async Task Pump(WebSocket ws, CancellationToken ct)
        {
            await foreach (var s in _out.Reader.ReadAllAsync(ct))
            {
                if (ws.State != WebSocketState.Open) break;
                await ws.SendAsync(Encoding.UTF8.GetBytes(s), WebSocketMessageType.Text, true, ct);
            }
            // hết hàng đợi vì server chủ động mời ra: đóng đàng hoàng để máy khách biết
            if (ws.State == WebSocketState.Open) await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", ct);
        }
    }

    public class Hub
    {
        public static readonly object Gate = new();
        readonly Dictionary<string, Room> _rooms = new();
        static readonly Random Rnd = new();
        const string CodeChars = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        // Chặn trên cho server công khai, để một người phá không làm sập cả server.
        const int MaxConnections = 400, MaxRooms = 100, MaxMessageChars = 8 * 1024;
        readonly HashSet<Conn> _conns = new();
        bool _draining;

        /// <summary>Sắp thay bằng server mới: màn đang chơi được chơi nốt, còn lại mời ra để vào server mới.</summary>
        public void Drain()
        {
            lock (Gate)
            {
                _draining = true;
                foreach (var c in _conns.ToList())
                {
                    if (c.Room?.InGame == true) { c.Room.WrapUp(); continue; }
                    c.Send(new NetMsg(NetType.Error) { msg = "Game vừa có bản mới, vào lại nhé" });
                    c.Close();
                }
            }
        }

        public int RoomCount { get { lock (Gate) return _rooms.Count; } }

        public Hub()
        {
            // nhịp chung cho hẹn giờ của mọi phòng (15 ms)
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    await Task.Delay(15);
                    lock (Gate) foreach (var r in _rooms.Values.ToList()) r.Tick();
                }
            });
        }

        public async Task Serve(WebSocket ws, CancellationToken ct)
        {
            var conn = new Conn();
            bool full;
            lock (Gate) { full = _draining || _conns.Count >= MaxConnections; if (!full) _conns.Add(conn); }
            if (full)
            {
                try { await ws.CloseAsync(WebSocketCloseStatus.PolicyViolation, "full", ct); } catch { }
                return;
            }
            var pump = conn.Pump(ws, ct);
            var buf = new byte[16 * 1024];
            var sb = new StringBuilder();
            try
            {
                while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var r = await ws.ReceiveAsync(buf, ct);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    if (sb.Length + r.Count > MaxMessageChars) break;
                    sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                    if (!r.EndOfMessage) continue;
                    var msg = Json.Read(sb.ToString());
                    sb.Clear();
                    if (msg != null) lock (Gate) Handle(conn, msg);
                }
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException) { }
            finally
            {
                lock (Gate) { Leave(conn); _conns.Remove(conn); }
                conn.Close();
                try { await pump; } catch { }
                if (ws.State == WebSocketState.Open)
                    try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); } catch { }
            }
        }

        void Handle(Conn c, NetMsg m)
        {
            switch (m.t)
            {
                case NetType.Ping: c.Send(new NetMsg(NetType.Pong) { version = NetConst.Protocol }); return;
                case NetType.Create:
                    {
                        Leave(c);
                        if (_draining || _rooms.Count >= MaxRooms) { c.Send(new NetMsg(NetType.Error) { msg = _draining ? "Game vừa có bản mới, vào lại nhé" : "Máy chủ đang đông, thử lại sau nhé" }); return; }
                        string code;
                        do code = new string(Enumerable.Range(0, 4).Select(_ => CodeChars[Rnd.Next(CodeChars.Length)]).ToArray());
                        while (_rooms.ContainsKey(code));
                        var room = new Room(code, m.settings ?? new NetSettings(), RemoveRoom);
                        _rooms[code] = room;
                        Log($"Tạo phòng {code}");
                        room.Join(c, Clean(m.name), m.character);
                        return;
                    }
                case NetType.Join:
                    {
                        Leave(c);
                        var code = (m.code ?? "").Trim().ToUpperInvariant();
                        if (!_rooms.TryGetValue(code, out var room)) { c.Send(new NetMsg(NetType.Error) { msg = $"Không có phòng {code}" }); return; }
                        room.Join(c, Clean(m.name), m.character);
                        return;
                    }
                case NetType.Leave: Leave(c); return;
                default: c.Room?.Handle(c, m); return;
            }
        }

        void Leave(Conn c)
        {
            if (c.Room == null) return;
            var r = c.Room;
            c.Room = null;
            r.Remove(c);
        }

        void RemoveRoom(Room r) { _rooms.Remove(r.Code); Log($"Đóng phòng {r.Code}"); }

        static string Clean(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length > 14) s = s[..14];
            return s.Length == 0 ? "Bạn" : s;
        }

        public static void Log(string s) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {s}");
    }

    public static class Net
    {
        public static IEnumerable<string> LocalAddresses()
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var a in ni.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                        yield return a.Address.ToString();
            }
        }
    }
}
