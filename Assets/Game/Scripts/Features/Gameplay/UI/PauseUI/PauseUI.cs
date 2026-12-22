using System;
using Game.Foundation.Tween;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;

namespace Game.Features.Gameplay.UI
{
    /// <summary>Popup tạm dừng: Tiếp tục, Hướng dẫn, Về phòng chờ, Thoát phòng, nút đóng. Vào/ra: co 0.8 ↔ 1 và mờ dần 0.2 giây.</summary>
    public class PauseUI : BaseUI
    {
        [SerializeField] ChunkyButton _resumeButton;
        [SerializeField] ChunkyButton _menuButton;
        [SerializeField] ChunkyButton _exitButton;
        [SerializeField] PressArea _closeButton;
        [Header("Hướng dẫn")]
        [SerializeField] TMP_Text _who;
        [SerializeField] ChunkyButton _helpButton;
        [SerializeField] GameObject _helpPanel;
        [SerializeField] ChunkyButton _helpBackButton;

        public event Action ResumeRequested, MenuRequested, ExitRequested;

        /// <summary>Nội dung trang Hướng dẫn. Gán lúc chạy nên sửa ở đây là đủ, không cần dựng lại prefab.</summary>
        public const string HelpText =
            "<color=#FFE14D>Cầm súng:</color> bấm (chạm) vào một người để bắn. Có 5 giây, hết giờ súng tự bắn bừa.\n\n" +
            "<color=#FFE14D>Ngồi cạnh người bị bắn:</color> kêu Á thật nhanh trước khi vòng đếm hết, bằng phím <b>Space</b> hoặc nút <b>Á</b> góc dưới phải. " +
            "Thời gian kêu Á ngắn dần: 1,5 giây lúc đầu, 1 giây khi người dẫn đầu đi được 40% chặng, 0,5 giây ở 20% cuối.\n\n" +
            "<color=#FFE14D>Người bị bắn:</color> im lặng, đừng kêu Á.\n" +
            "<color=#FFE14D>Người khác:</color> không bấm gì.\n\n" +
            "<color=#FFE14D>Điểm:</color> kêu Á đúng và kịp +1. Làm sai (kêu nhầm, kêu chậm) −1, điểm có thể xuống âm. Người bắn được +1 cho mỗi người sai. Ai chạm điểm đích trước là thắng.\n\n" +
            "<color=#FFE14D>Tạm dừng:</color> phím <b>P</b> hoặc <b>Esc</b>, hoặc nút dừng góc trên phải. Một người dừng là cả phòng cùng dừng.";


        void Awake()
        {
            _resumeButton.Clicked += () => ResumeRequested?.Invoke();
            _menuButton.Clicked += () => MenuRequested?.Invoke();
            _exitButton.Clicked += () => ExitRequested?.Invoke();
            _closeButton.Click += () => ResumeRequested?.Invoke();
            if (_helpButton != null) _helpButton.Clicked += () => ShowHelp(true);
            var body = _helpPanel != null ? _helpPanel.transform.Find("Body")?.GetComponent<TMP_Text>() : null;
            if (body != null) body.text = HelpText;
            if (_helpBackButton != null) _helpBackButton.Clicked += () => ShowHelp(false);
        }

        /// <summary>Dòng cho biết ai đã dừng game.</summary>
        public void SetWho(string rich) { if (_who != null) _who.text = rich ?? ""; }

        public void ShowHelp(bool on) { if (_helpPanel != null) _helpPanel.SetActive(on); }

        public override void Show()
        {
            base.Show();
            ShowHelp(false);
            Tweener.Run(200, k => _content.localScale = Vector3.one * Mathf.Lerp(.8f, 1, Tweener.EaseOut(k)), null, this, unscaled: true);
        }
    }
}
