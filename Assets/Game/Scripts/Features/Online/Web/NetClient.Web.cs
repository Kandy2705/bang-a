#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Game.Features.Online.Shared;
using UnityEngine;

namespace Game.Features.Online
{
    /// <summary>
    /// Bản trình duyệt của NetClient: dùng WebSocket của trình duyệt (BangA.jslib) vì WebGL không có
    /// ClientWebSocket và luồng nền. Cùng tên, cùng hàm với bản máy tính nên phần còn lại của game không cần biết.
    /// </summary>
    public class NetClient : IDisposable
    {
        [DllImport("__Internal")] static extern void BangA_WsOpen(string url);
        [DllImport("__Internal")] static extern int BangA_WsState();
        [DllImport("__Internal")] static extern void BangA_WsSend(string s);
        [DllImport("__Internal")] static extern string BangA_WsRecv();
        [DllImport("__Internal")] static extern void BangA_WsClose();

        const int Opening = 1, Open = 2;
        /// <summary>Server miễn phí ngủ khi 15 phút không có tin nào: phòng chờ lâu vẫn phải gửi đều.</summary>
        const float KeepAliveSeconds = 120;

        bool _open;
        float _nextPing;

        public string Url { get; private set; }
        public bool Connected => _open && BangA_WsState() == Open;
        public event Action<NetMsg> Received;
        public event Action<string> Disconnected;

        public async Task<string> Connect(string address, int timeoutMs = 4000)
        {
            Close();
            Url = address;
            BangA_WsOpen(address);
            float until = Time.realtimeSinceStartup + timeoutMs / 1000f;
            while (BangA_WsState() == Opening && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
            if (BangA_WsState() != Open) { BangA_WsClose(); return "Không kết nối được tới máy chủ"; }
            _open = true;
            _nextPing = Time.realtimeSinceStartup + KeepAliveSeconds;
            return null;
        }

        public void Send(NetMsg m) { if (Connected) BangA_WsSend(JsonUtility.ToJson(m)); }

        public void Pump()
        {
            if (!_open) return;
            string s;
            while (_open && (s = BangA_WsRecv()) != null)
            {
                NetMsg m = null;
                try { m = JsonUtility.FromJson<NetMsg>(s); } catch { }
                if (m != null && !string.IsNullOrEmpty(m.t)) Received?.Invoke(m);
            }
            if (!_open) return;
            if (BangA_WsState() != Open) { Close(); Disconnected?.Invoke("Mất kết nối tới máy chủ"); return; }
            if (Time.realtimeSinceStartup >= _nextPing)
            {
                _nextPing = Time.realtimeSinceStartup + KeepAliveSeconds;
                Send(new NetMsg(NetType.Ping));
            }
        }

        public void Close() { if (!_open) return; _open = false; BangA_WsClose(); }
        public void Dispose() => Close();
    }
}
#endif
