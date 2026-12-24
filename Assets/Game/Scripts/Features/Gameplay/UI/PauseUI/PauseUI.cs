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

        void Awake()
        {
            _resumeButton.Clicked += () => ResumeRequested?.Invoke();
            _menuButton.Clicked += () => MenuRequested?.Invoke();
            _exitButton.Clicked += () => ExitRequested?.Invoke();
            _closeButton.Click += () => ResumeRequested?.Invoke();
            if (_helpButton != null) _helpButton.Clicked += () => ShowHelp(true);
            if (_helpBackButton != null) _helpBackButton.Clicked += () => ShowHelp(false);

            // nút tròn bật/tắt âm thanh và nhạc nền: nằm sẵn trong prefab (Content/SoundToggles).
            // Prefab cũ chưa có thì tạo tạm lúc chạy, ở khoảng trống dưới nút Thoát phòng.
            if (_content != null && _content.Find("SoundToggles") == null && _exitButton != null
                && SoundToggles.FitBelow(_content, (RectTransform)_exitButton.transform, out var pos, out var size))
                SoundToggles.BuildRow(_content, pos, size);
        }

        /// <summary>Dòng cho biết ai đã dừng game.</summary>
        public void SetWho(string rich) { if (_who != null) _who.text = rich ?? ""; }

        /// <summary>Nội dung trang Hướng dẫn của trò đang chơi (MiniGameSO.Help).</summary>
        public void SetHelp(string text)
        {
            var body = _helpPanel != null ? _helpPanel.transform.Find("Body")?.GetComponent<TMP_Text>() : null;
            if (body == null) return;
            body.text = text;
            // chữ đã ngắn lại nên cho to hơn (vẫn tự co nếu không vừa khung)
            body.fontSizeMax = Mathf.Max(body.fontSizeMax, 44f);
            body.fontSize = body.fontSizeMax;
        }

        public void ShowHelp(bool on) { if (_helpPanel != null) _helpPanel.SetActive(on); }

        public override void Show()
        {
            base.Show();
            ShowHelp(false);
            Tweener.Run(200, k => _content.localScale = Vector3.one * Mathf.Lerp(.8f, 1, Tweener.EaseOut(k)), null, this, unscaled: true);
        }
    }
}
