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
        [Tooltip("Các nút của hộp, ẩn đi lúc xem hướng dẫn")] [SerializeField] GameObject _menu;
        [SerializeField] GameObject _helpPanel;
        [SerializeField] ChunkyButton _helpBackButton;

        public event Action ResumeRequested, MenuRequested, ExitRequested;

        void Awake()
        {
            _resumeButton.Clicked += () => ResumeRequested?.Invoke();
            _menuButton.Clicked += () => MenuRequested?.Invoke();
            _exitButton.Clicked += () => ExitRequested?.Invoke();
            _closeButton.Click += () => ResumeRequested?.Invoke();
            _helpButton.Clicked += () => ShowHelp(true);
            _helpBackButton.Clicked += () => ShowHelp(false);
        }

        /// <summary>Dòng cho biết ai đã dừng game.</summary>
        public void SetWho(string rich) { if (_who != null) _who.text = rich ?? ""; }

        /// <summary>Nội dung trang Hướng dẫn của trò đang chơi (MiniGameSO.Help).</summary>
        public void SetHelp(string text)
        {
            var body = _helpPanel.transform.Find("Body").GetComponent<TMP_Text>();
            body.text = text;
            // chữ đã ngắn lại nên cho to hơn (vẫn tự co nếu không vừa khung)
            body.fontSizeMax = Mathf.Max(body.fontSizeMax, 44f);
            body.fontSize = body.fontSizeMax;
        }

        public void ShowHelp(bool on) { _helpPanel.SetActive(on); _menu.SetActive(!on); }

        public override void Show()
        {
            base.Show();
            ShowHelp(false);
            Tweener.Run(200, k => _content.localScale = Vector3.one * Mathf.Lerp(.8f, 1, Tweener.EaseOut(k)), null, this, unscaled: true);
        }
    }
}
