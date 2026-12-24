// Bộ giao diện v2: cột kết quả lượt, tạm dừng.
using Game.Features.Gameplay.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    public static partial class BangABuilder
    {
        static GameObject MakeResultColumn()
        {
            var root = Node("ResultColumn", null);
            Size(root, 300, 520);
            var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 300; le.preferredHeight = 520;
            var body = Img(root, "Body", PoseTex + "char_boy_idle.png", Color.white);
            Place(body.rectTransform, new Vector2(.5f, 1), Vector2.zero, new Vector2(.5f, 1)); Size(body.rectTransform, 300, 300); body.preserveAspect = true;
            var tag = Img(root, "NameTag", CommonArt + "cont_name_9slice.png", Color.white, Image.Type.Sliced, 1.15f);
            Place(tag.rectTransform, new Vector2(.5f, 1), new Vector2(0, -330)); Size(tag.rectTransform, 200, 60);
            var name = Txt(tag.rectTransform, "Name", "Tên", 32, Color.white, TextAlignmentOptions.Center, true);
            Stretch(name.rectTransform, 10, 0, -10, 0); name.overflowMode = TextOverflowModes.Ellipsis;
            var delta = Txt(root, "Delta", "+1", 100, Hex("#3CC35A"), TextAlignmentOptions.Center);
            delta.fontSharedMaterial = _outlineWhite;
            delta.enableAutoSizing = true; delta.fontSizeMin = 40; delta.fontSizeMax = 100;
            Place(delta.rectTransform, new Vector2(.5f, 0), new Vector2(0, 60)); Size(delta.rectTransform, 300, 120);
            var v = root.gameObject.AddComponent<ResultColumnView>();
            Wire(v, ("_body", body), ("_name", name), ("_delta", delta));
            return root.gameObject;
        }

        /* ---------- tạm dừng ---------- */
        static GameObject MakePauseUI(Prefabs p)
        {
            var root = Node("PauseUI", null);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            Dim(root);
            var content = Img(root, "Content", CommonArt + "cont_navy_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Center(content, 0, 0, 680, 1000);
            var close = RoundButton(content, "CloseButton", "btn_close.png", null, 110, 0);
            Place((RectTransform)close.transform, Vector2.one, new Vector2(-18, -18));
            var head = Node("Header", content); Center(head, 0, 400, 600, 110);
            var hi = Img(head, "Icon", CommonArt + "ico_pause.png", Color.white); Center(hi.rectTransform, -170, 0, 84, 84); hi.preserveAspect = true;
            var title = Txt(head, "Title", "Tạm dừng", 76, Color.white, TextAlignmentOptions.MidlineLeft, true);
            Center(title.rectTransform, 70, 0, 380, 110);
            var who = Txt(content, "Who", "", 34, Color.white, TextAlignmentOptions.Center, false);
            Center(who.rectTransform, 0, 318, 600, 50);
            who.enableAutoSizing = true; who.fontSizeMin = 22; who.fontSizeMax = 34;
            var resume = Button(p, content, "ResumeButton", "Tiếp tục", BtnYellow, 520, 150, 56, "ico_play.png");
            Center((RectTransform)resume.transform, 0, 200, 520, 150);
            var help = Button(p, content, "HelpButton", "Hướng dẫn", BtnPurple, 520, 150, 50, "ico_help.png");
            Center((RectTransform)help.transform, 0, 30, 520, 150);
            var menu = Button(p, content, "MenuButton", "Về phòng chờ", BtnPurple, 520, 150, 50, "ico_home.png");
            Center((RectTransform)menu.transform, 0, -140, 520, 150);
            var exit = Button(p, content, "ExitButton", "Thoát phòng", BtnRed, 520, 150, 50, "ico_exit.png");
            Center((RectTransform)exit.transform, 0, -310, 520, 150);

            // trang hướng dẫn: phủ lên nội dung hộp tạm dừng
            var helpPanel = Img(content, "HelpPanel", CommonArt + "cont_navy_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Stretch(helpPanel);
            helpPanel.GetComponent<Image>().raycastTarget = true;
            var htitle = Txt(helpPanel, "Title", "Cách chơi", 70, Color.white, TextAlignmentOptions.Center, true);
            Center(htitle.rectTransform, 0, 400, 600, 100);
            var body = Txt(helpPanel, "Body", HelpText, 30, Color.white, TextAlignmentOptions.TopLeft, false);
            Center(body.rectTransform, 0, 20, 590, 620);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true; body.fontSizeMin = 20; body.fontSizeMax = 30;
            body.lineSpacing = 4;
            var back = Button(p, helpPanel, "HelpBackButton", "Quay lại", BtnYellow, 420, 130, 50, "ico_back.png");
            Center((RectTransform)back.transform, 0, -390, 420, 130);
            helpPanel.gameObject.SetActive(false);

            var ui = root.gameObject.AddComponent<PauseUI>();
            Wire(ui, ("_content", content), ("_resumeButton", resume), ("_menuButton", menu), ("_exitButton", exit), ("_closeButton", close),
                ("_who", who), ("_helpButton", help), ("_helpPanel", helpPanel.gameObject), ("_helpBackButton", back));
            return root.gameObject;
        }

        const string HelpText = BangAHelp;
    }
}
