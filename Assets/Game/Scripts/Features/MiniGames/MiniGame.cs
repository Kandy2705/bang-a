using System;
using System.Collections;
using System.Collections.Generic;
using Game.Features.Gameplay;
using Game.Features.Online.Shared;
using Game.Foundation.Audio;
using UnityEngine;

namespace Game.Features.MiniGames
{
    /// <summary>Người ngồi trong ván, theo số ghế của server.</summary>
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
        public int Me;
        public string RoomText = "";
        public NetSettings Settings = new NetSettings();
        /// <summary>Tin "begin" của server (người bắn đầu...).</summary>
        public NetMsg Begin = new NetMsg();
        /// <summary>Gửi lệnh của người chơi cho trọng tài (server, hoặc trọng tài chạy tại chỗ khi chơi thử).</summary>
        public Action<NetMsg> Send;

        public string NameOf(int seat) => seat == Me ? "Bạn" : Esc(Players[seat].Name);
        /// <summary>Tên người chơi tự đặt: bỏ dấu nhọn để không thành lệnh định dạng chữ.</summary>
        public static string Esc(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");
    }

    /// <summary>Kết quả một ván, để màn người thắng dùng chung hiện ra.</summary>
    public class MiniGameResult
    {
        /// <summary>Ghế theo thứ hạng, người thắng đứng đầu.</summary>
        public List<int> Ranking;
        /// <summary>Điểm từng ghế, null nếu trò không tính điểm.</summary>
        public int[] Scores;
        /// <summary>Hình người thắng, null thì dùng tư thế reo mừng chung.</summary>
        public Sprite WinnerBody;
    }

    /// <summary>
    /// Gốc của mọi màn chơi, gắn ở prefab mà MiniGameSO trỏ tới. Prefab chỉ tồn tại trong lúc chơi:
    /// MiniGameLoader tạo nó khi ván bắt đầu và huỷ khi thôi chơi, nên đừng giữ gì cần dùng lại cho ván sau.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        protected MiniGameContext Ctx { get; private set; }

        public event Action PauseRequested;
        /// <summary>Chạm vào một người để tắt/mở tiếng họ.</summary>
        public event Action<int> PlayerClicked;
        public event Action<MiniGameResult> Finished;

        protected void AskPause() => PauseRequested?.Invoke();
        protected void ClickPlayer(int seat) => PlayerClicked?.Invoke(seat);
        protected void Finish(MiniGameResult r) => Finished?.Invoke(r);

        /// <summary>Nạp thêm đồ riêng của trò trước khi hiện ra (vd. tư thế cầm súng của những người trong ván).</summary>
        public virtual IEnumerator Preload(MiniGameContext ctx) { yield break; }

        public void Begin(MiniGameContext ctx) { Ctx = ctx; OnBegin(); }

        /// <summary>Dựng bàn và bắt đầu.</summary>
        protected abstract void OnBegin();
        /// <summary>Tin của trọng tài dành cho trò này.</summary>
        public abstract void OnMessage(NetMsg m);
        /// <summary>Đang chơi, tạm dừng được. False khi đã xong ván.</summary>
        public abstract bool Playing { get; }
        public bool Paused { get; set; }
        public abstract void Toast(string rich, float ms);
        /// <summary>Cập nhật biểu tượng mic: hỏi mã kênh nói và mic của từng ghế.</summary>
        public abstract void SetVoices(Func<int, (string id, bool mic)> of);
    }
}
