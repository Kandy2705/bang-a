using System;
using Game.Foundation.Audio;
using Game.Foundation.Tween;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.UI
{
    /// <summary>
    /// Hai nút tròn bật/tắt "Âm thanh" và "Nhạc nền". Bật: icon thường; tắt: icon gạch chéo.
    /// Hình: Assets/Game/Resources/SoundUI/sound_on, sound_off, music_on, music_off (thay file là đổi hình).
    /// Hàng nút nằm sẵn trong prefab, kéo chỉnh tay được: bảng Tạm dừng (PauseUI, Content/SoundToggles)
    /// và hộp Cài đặt của màn chính (OnlineUI, SettingsPopup/Panel/SoundToggles).
    /// </summary>
    public class SoundToggles : MonoBehaviour
    {
        const string Art = "SoundUI/";
        const float LabelH = 56, Gap = 24;

        [SerializeField] Image _soundButton;
        [SerializeField] Image _musicButton;

        Sprite _soundOn, _soundOff, _musicOn, _musicOff;
        bool _wired;

        void Awake() => Wire();

        void Wire()
        {
            if (_wired) return;
            _wired = true;
            _soundOn = Load("sound_on"); _soundOff = Load("sound_off");
            _musicOn = Load("music_on"); _musicOff = Load("music_off");
            Hook(_soundButton, () => SfxService.SfxOn = !SfxService.SfxOn);
            Hook(_musicButton, () => SfxService.MusicOn = !SfxService.MusicOn);
        }

        static Sprite Load(string n) => Resources.Load<Sprite>(Art + n);

        static void Hook(Image img, Action toggle)
        {
            if (img == null) return;
            img.raycastTarget = true;
            var press = img.GetComponent<PressArea>();
            if (press == null) press = img.gameObject.AddComponent<PressArea>();
            var rt = img.rectTransform;
            press.Down += () => rt.localScale = Vector3.one * .92f;
            press.Up += () => rt.localScale = Vector3.one;
            press.Click += () =>
            {
                toggle();
                Tweener.Run(180, k => rt.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .5f, 1 }, new[] { .92f, 1.06f, 1f }), () => rt.localScale = Vector3.one, rt, unscaled: true);
            };
        }

        void OnEnable() { Wire(); SfxService.Changed += Refresh; Refresh(); }
        void OnDisable() => SfxService.Changed -= Refresh;

        void Refresh()
        {
            Set(_soundButton, SfxService.SfxOn ? _soundOn : _soundOff);
            Set(_musicButton, SfxService.MusicOn ? _musicOn : _musicOff);
        }

        static void Set(Image img, Sprite sp) { if (img != null && sp != null) img.sprite = sp; }

        /* ---------- dựng hàng nút (dùng được cả trong Editor để gắn vào prefab) ---------- */

        /// <summary>Tạo hàng 2 nút tròn tại <paramref name="pos"/> (tâm hàng, theo tâm <paramref name="parent"/>).
        /// Có <paramref name="labelTemplate"/> thì thêm chữ "Âm thanh"/"Nhạc nền" phía trên mỗi nút.</summary>
        public static SoundToggles BuildRow(RectTransform parent, Vector2 pos, float size, TMP_Text labelTemplate = null, float spacing = 90)
        {
            float labelH = labelTemplate != null ? LabelH : 0;
            var row = Node("SoundToggles", parent, pos, new Vector2(size * 2 + spacing, size + labelH));
            // nằm dưới các lớp phủ kéo giãn (vd. trang Hướng dẫn) để không đè lên chúng
            foreach (RectTransform c in parent)
                if (c != row && c.anchorMin != c.anchorMax) { row.SetSiblingIndex(c.GetSiblingIndex()); break; }
            var t = row.gameObject.AddComponent<SoundToggles>();
            float x = (size + spacing) / 2;
            t._soundButton = MakeButton(row, "SoundButton", "Âm thanh", Load("sound_on"), new Vector2(-x, 0), size, labelTemplate);
            t._musicButton = MakeButton(row, "MusicButton", "Nhạc nền", Load("music_on"), new Vector2(x, 0), size, labelTemplate);
            // AddComponent đã chạy Awake/OnEnable lúc hai nút chưa được gán: nối sự kiện lại ngay bây giờ
            t._wired = false; t.Wire(); t.Refresh();
            return t;
        }

        static Image MakeButton(RectTransform row, string name, string label, Sprite sp, Vector2 pos, float size, TMP_Text template)
        {
            float labelH = template != null ? LabelH : 0;
            var holder = Node(name.Replace("Button", ""), row, pos, new Vector2(size + 60, size + labelH));
            if (template != null)
            {
                var l = UnityEngine.Object.Instantiate(template, holder);
                l.name = "Label";
                l.gameObject.SetActive(true);
                l.text = label;
                l.alignment = TextAlignmentOptions.Center;
                l.enableAutoSizing = true; l.fontSizeMin = 20; l.fontSizeMax = 40;
                var lr = l.rectTransform;
                lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(.5f, 1);
                lr.anchoredPosition = Vector2.zero; lr.sizeDelta = new Vector2(size + 60, LabelH);
            }
            var b = Node(name, holder, new Vector2(0, -labelH / 2), new Vector2(size, size));
            var img = b.gameObject.AddComponent<Image>();
            img.sprite = sp; img.preserveAspect = true; img.raycastTarget = true;
            b.gameObject.AddComponent<PressArea>();
            return img;
        }

        static RectTransform Node(string name, RectTransform parent, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        /// <summary>Thêm hàng nút có chữ vào <paramref name="box"/>, dưới phần tử thấp nhất; hộp được nới dài xuống cho vừa.</summary>
        public static SoundToggles AddRow(RectTransform box, TMP_Text labelTemplate)
        {
            if (box == null || box.GetComponentInChildren<SoundToggles>(true) != null || Load("sound_on") == null) return null;
            const float size = 150;
            float bottom = float.MaxValue;
            var corners = new Vector3[4];
            foreach (RectTransform c in box)
            {
                if (!c.gameObject.activeSelf || c.anchorMin.y != c.anchorMax.y) continue;
                c.GetWorldCorners(corners);
                bottom = Mathf.Min(bottom, box.InverseTransformPoint(corners[0]).y);
            }
            if (bottom == float.MaxValue) bottom = box.rect.yMin + Gap;
            float height = size + (labelTemplate != null ? LabelH : 0);
            float d = height + Gap;
            float y0 = bottom - box.rect.center.y;
            GrowDown(box, d);
            return BuildRow(box, new Vector2(0, y0 + d / 2 - Gap - height / 2), size, labelTemplate);
        }

        /// <summary>
        /// Phần giữa tiêu đề và hàng nút bị ẩn đi (bản web không có ô máy chủ): kéo hàng nút lên sát tiêu đề và thu hộp lại.
        /// Tính từ vị trí đang có trong prefab nên không làm mất chỉnh tay (trái/phải, cỡ nút, khoảng cách dưới đáy hộp).
        /// </summary>
        public static void CloseGap(RectTransform box, RectTransform title)
        {
            var row = box.GetComponentInChildren<SoundToggles>(true)?.transform as RectTransform;
            if (row == null || title == null || row.parent != box) return;
            var corners = new Vector3[4];
            title.GetWorldCorners(corners);
            float d = box.InverseTransformPoint(corners[0]).y - Gap;
            row.GetWorldCorners(corners);
            d -= box.InverseTransformPoint(corners[1]).y;
            if (d <= 0) return;
            box.sizeDelta -= new Vector2(0, d);
            box.anchoredPosition += new Vector2(0, d * (1 - box.pivot.y));   // mép trên hộp đứng yên
            row.anchoredPosition += new Vector2(0, d * row.anchorMin.y);
        }

        static void GrowDown(RectTransform box, float d)
        {
            box.sizeDelta += new Vector2(0, d);
            box.anchoredPosition -= new Vector2(0, d * (1 - box.pivot.y));
            Keep(box, d);
        }

        static void Keep(RectTransform box, float d)
        {
            foreach (RectTransform c in box)
            {
                if (c.anchorMin.y == c.anchorMax.y) c.anchoredPosition += new Vector2(0, d * (1 - c.anchorMin.y));
                else if (c.anchorMin.y == 0 && c.anchorMax.y == 1) Keep(c, d);
            }
        }

        /// <summary>Vị trí và cỡ nút cho khoảng trống dưới <paramref name="above"/> trong hộp <paramref name="box"/> (cả hai neo giữa).</summary>
        public static bool FitBelow(RectTransform box, RectTransform above, out Vector2 pos, out float size)
        {
            float top = above.anchoredPosition.y - above.rect.height * above.pivot.y;
            float bottom = box.rect.yMin;
            float room = top - bottom;
            size = Mathf.Min(150, room - 40);
            pos = new Vector2(0, (top + bottom) / 2);
            return size >= 90;
        }
    }
}
