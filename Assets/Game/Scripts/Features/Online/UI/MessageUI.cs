using System;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;

namespace Game.Features.Online.UI
{
    /// <summary>Hộp một câu và một hai nút: mất kết nối (SV13), hỏi trước khi rời phòng (SV14), thông báo (SV15).</summary>
    public class MessageUI : BaseUI
    {
        [SerializeField] TMP_Text _text;
        [Tooltip("Nút chính: Thử lại, Rời phòng, OK")] [SerializeField] ChunkyButton _ok;
        [Tooltip("Nút còn lại: Màn chính, Ở lại. Có thể trống")] [SerializeField] ChunkyButton _cancel;
        [SerializeField] PressArea _close;

        Action _onOk, _onCancel;
        bool _busy;
        float _frame;   // phần của khung ngoài dòng chữ: nơ, hình, nút, khoảng trống

        void Awake()
        {
            _frame = _content.rect.height - _text.rectTransform.rect.height;
            _ok.Clicked += () => { if (!_busy) _onOk?.Invoke(); };
            if (_cancel != null) _cancel.Clicked += () => _onCancel?.Invoke();
            if (_close != null) _close.Click += () => _onCancel?.Invoke();
        }

        /// <param name="text">null: giữ câu có sẵn trong prefab.</param>
        public void Bind(string text, Action ok, Action cancel = null)
        {
            Text = text ?? Text;
            _onOk = ok; _onCancel = cancel;
            SetBusy(false);
        }

        public string Text
        {
            get => _text.text;
            set
            {
                _text.text = value;
                // khung cao vừa đúng số dòng chữ, khoảng trống luôn đều
                _content.sizeDelta = new Vector2(_content.sizeDelta.x, _frame + _text.GetPreferredValues(value, _text.rectTransform.rect.width, 0).y);
            }
        }

        /// <summary>Đang làm dở: nút chính mờ và không bấm được.</summary>
        public void SetBusy(bool on) { _busy = on; _ok.SetFill(on ? new Color(.8f, .8f, .8f) : Color.white); }
    }
}
