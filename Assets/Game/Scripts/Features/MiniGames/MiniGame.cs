using System;
using System.Collections;
using System.Collections.Generic;
using Game.Features.Gameplay;
using Game.Features.Online.Shared;
using Game.Foundation.Audio;
using UnityEngine;

namespace Game.Features.MiniGames
{
    /// <summary>Người ngồi trong bàn của màn này, theo thứ tự server gửi.</summary>
    public class MiniGamePlayer
    {
        public string Name;
        public CharacterData Look;
    }

    /// <summary>Những gì một trò cần để bắt đầu.</summary>
    public class MiniGameContext
    {
        public MiniGameSO Info;
        public SfxService Sfx;
        public List<MiniGamePlayer> Players;
        /// <summary>Chỗ của bạn trong bàn, -1 khi bạn đã bị loại và đang ngồi xem.</summary>
        public int Me;
        public bool Watching => Me < 0;
        public string RoomText = "";
        /// <summary>"Màn 2/5". Rỗng khi chơi thử một trò.</summary>
        public string RoundText = "";
        public NetSettings Settings = new NetSettings();
        /// <summary>Tin "begin" của server (người bắn đầu...).</summary>
        public NetMsg Begin = new NetMsg();
        /// <summary>Gửi lệnh của người chơi cho trọng tài (server, hoặc trọng tài chạy tại chỗ khi chơi thử).</summary>
        public Action<NetMsg> Send;

        public string NameOf(int seat) => seat == Me ? "Bạn" : Esc(Players[seat].Name);
        /// <summary>Tên người chơi tự đặt: bỏ dấu nhọn để không thành lệnh định dạng chữ.</summary>
        public static string Esc(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");
    }

    /// <summary>
    /// Gốc của mọi màn chơi, gắn ở prefab mà MiniGameSO trỏ tới. Prefab chỉ tồn tại trong lúc chơi:
    /// MiniGameLoader tạo nó khi vào màn và huỷ khi hết màn, nên đừng giữ gì cần dùng lại cho màn sau.
    /// Trò chỉ lo diễn tới lúc biết ai bị loại; màn kết quả và chuyển màn là việc của GameplayController.Party.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        protected MiniGameContext Ctx { get; private set; }

        public event Action PauseRequested;
        /// <summary>Chạm vào một người để tắt/mở tiếng họ.</summary>
        public event Action<int> PlayerClicked;

        protected void AskPause() => PauseRequested?.Invoke();
        protected void ClickPlayer(int seat) => PlayerClicked?.Invoke(seat);

        /// <summary>Nạp thêm đồ riêng của trò trước khi hiện ra (vd. tư thế cầm súng của những người trong ván).</summary>
        public virtual IEnumerator Preload(MiniGameContext ctx) { yield break; }

        public void Begin(MiniGameContext ctx) { Ctx = ctx; OnBegin(); }

        /// <summary>Dựng bàn và bắt đầu.</summary>
        protected abstract void OnBegin();
        /// <summary>Tin của trọng tài dành cho trò này.</summary>
        public abstract void OnMessage(NetMsg m);
        /// <summary>Đang chơi, tạm dừng được. False khi đã xong màn.</summary>
        public abstract bool Playing { get; }
        public bool Paused { get; set; }
        public abstract void Toast(string rich, float ms);
        /// <summary>Cập nhật biểu tượng mic: hỏi mã kênh nói và mic của từng ghế.</summary>
        public abstract void SetVoices(Func<int, (string id, bool mic)> of);
    }
}
