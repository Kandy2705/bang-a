#if !UNITY_WEBGL || UNITY_EDITOR   // bản trình duyệt: Web/NetClient.Web.cs
using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Game.Features.Online.Shared;
using UnityEngine;

namespace Game.Features.Online
{
    /// <summary>
    /// Kết nối WebSocket tới server Bằng Á. Nhận tin ở luồng nền, xếp hàng,
    /// rồi Pump() đẩy ra luồng chính mỗi khung hình (gọi từ Update).
    /// Chỉ dùng thư viện có sẵn của .NET (System.Net.WebSockets), không cần package ngoài.
    /// </summary>
    public class NetClient : IDisposable
    {
        ClientWebSocket _ws;
        CancellationTokenSource _cts;
        readonly ConcurrentQueue<NetMsg> _in = new ConcurrentQueue<NetMsg>();
        readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        volatile string _closed;      // lý do mất kết nối, báo một lần qua Pump
        bool _reported;

        public string Url { get; private set; }
        public bool Connected => _ws != null && _ws.State == WebSocketState.Open;
        public event Action<NetMsg> Received;
        public event Action<string> Disconnected;

        /// <summary>"192.168.1.5", "192.168.1.5:5080" hay "ws://..." đều được.</summary>
        public static string NormalizeUrl(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) s = "localhost";
            if (!s.StartsWith("ws://") && !s.StartsWith("wss://")) s = "ws://" + s;
            var u = new Uri(s);
            if (u.Scheme == "wss" && u.IsDefaultPort) return $"wss://{u.Host}{(u.AbsolutePath == "/" ? "/ws" : u.AbsolutePath)}";   // server trên mạng
            int port = u.IsDefaultPort && !s.Substring(s.IndexOf("//") + 2).Contains(":") ? NetConst.DefaultPort : u.Port;
            string path = u.AbsolutePath == "/" || u.AbsolutePath == "" ? "/ws" : u.AbsolutePath;
            return $"{u.Scheme}://{u.Host}:{port}{path}";
        }

        public async Task<string> Connect(string address, int timeoutMs = 4000)
        {
            Close();
            try { Url = NormalizeUrl(address); }
            catch { return "Địa chỉ server không hợp lệ"; }
            _ws = new ClientWebSocket();
            _ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            _cts = new CancellationTokenSource();
            _closed = null; _reported = false;
            var ws = _ws; var ct = _cts.Token;
            try
            {
                var connect = ws.ConnectAsync(new Uri(Url), ct);
                if (await Task.WhenAny(connect, Task.Delay(timeoutMs)) != connect) { Close(); return $"Không kết nối được tới {Url} (quá {timeoutMs / 1000} giây)"; }
                await connect;
            }
            catch (Exception e) { Close(); return $"Không kết nối được tới {Url}: {e.Message}"; }
            _ = Task.Run(() => ReceiveLoop(ws, ct));
            return null;
        }

        async Task ReceiveLoop(ClientWebSocket ws, CancellationToken ct)
        {
            var buf = new byte[16 * 1024];
            var sb = new StringBuilder();
            try
            {
                while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf), ct).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                    if (!r.EndOfMessage) continue;
                    NetMsg m = null;
                    try { m = JsonUtility.FromJson<NetMsg>(sb.ToString()); } catch { }
                    sb.Clear();
                    if (m != null && !string.IsNullOrEmpty(m.t)) _in.Enqueue(m);
                }
                if (!ct.IsCancellationRequested) _closed = "Server đã đóng kết nối";
            }
            catch (Exception e) { if (!ct.IsCancellationRequested) _closed = "Mất kết nối tới server (" + e.Message + ")"; }
        }

        public void Send(NetMsg m)
        {
            if (!Connected) return;
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(m));
            var ws = _ws; var ct = _cts.Token;
            _ = Task.Run(async () =>
            {
                await _sendLock.WaitAsync(ct).ConfigureAwait(false);
                try { await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct).ConfigureAwait(false); }
                catch (Exception e) { if (!ct.IsCancellationRequested) _closed = "Gửi tin thất bại (" + e.Message + ")"; }
                finally { _sendLock.Release(); }
            });
        }

        /// <summary>Gọi ở luồng chính mỗi khung hình.</summary>
        public void Pump()
        {
            while (_in.TryDequeue(out var m)) Received?.Invoke(m);
            if (_closed != null && !_reported && _ws != null)
            {
                _reported = true;
                var why = _closed;
                Close();
                Disconnected?.Invoke(why);
            }
        }

        public void Close()
        {
            if (_ws == null) return;
            var ws = _ws; var cts = _cts;
            _ws = null; _cts = null;
            while (_in.TryDequeue(out _)) { }
            try
            {
                if (ws.State == WebSocketState.Open)
                    _ = ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).ContinueWith(_ => { cts.Cancel(); ws.Dispose(); });
                else { cts.Cancel(); ws.Dispose(); }
            }
            catch { }
        }

        public void Dispose() => Close();
    }
}
#endif
