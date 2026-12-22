// Bộ giao diện v2: trong ván (PlayUI + popup kết quả lượt), tạm dừng, màn thắng.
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
        static GameObject MakeScoreRow()
        {
            var root = Node("ScoreRow", null);
            Size(root, 260, 54);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 54;
            var divider = Img(root, "Divider", null, new Color(1, 1, 1, .35f)); Anchors(divider.rectTransform, 0, 0, 1, 0); divider.rectTransform.sizeDelta = new Vector2(0, 2); divider.rectTransform.anchoredPosition = new Vector2(0, -4);
            var avatar = Img(root, "Avatar", CharArt + "char_boy_avatar.png", Color.white);
            Place(avatar.rectTransform, new Vector2(0, .5f), new Vector2(32, 0)); Size(avatar.rectTransform, 56, 56); avatar.preserveAspect = true;
            var crown = Img(root, "Crown", CommonArt + "ico_crown.png", Color.white);
            Place(crown.rectTransform, new Vector2(0, .5f), new Vector2(32, 0)); Size(crown.rectTransform, 52, 46); crown.preserveAspect = true;
            var name = Txt(root, "Name", "Tên", 34, Color.white, TextAlignmentOptions.MidlineLeft, true);
            Stretch(name.rectTransform, 66, 0, -56, 0); name.overflowMode = TextOverflowModes.Ellipsis;
            var score = Txt(root, "Score", "0", 34, Color.white, TextAlignmentOptions.MidlineRight, true);
            Stretch(score.rectTransform, 200, 0, -12, 0);
            var v = root.gameObject.AddComponent<ScoreRowView>();
            Wire(v, ("_divider", divider), ("_avatar", avatar), ("_crown", crown), ("_name", name), ("_score", score));
            return root.gameObject;
        }

        static GameObject MakeResultColumn()
        {
            var root = Node("ResultColumn", null);
            Size(root, 300, 520);
            var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 300; le.preferredHeight = 520;
            var body = Img(root, "Body", CharArt + "char_boy_idle.png", Color.white);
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

        /* ---------- trong ván ---------- */
        static GameObject MakePlayUI(Prefabs p)
        {
            var root = Node("PlayUI", null);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            var content = Node("Content", root); Stretch(content);

            var mode = Txt(content, "ModeText", "", 26, new Color(1, 1, 1, .85f), TextAlignmentOptions.BottomLeft, true);
            Place(mode.rectTransform, Vector2.zero, new Vector2(30, 24), Vector2.zero); Size(mode.rectTransform, 900, 40);

            // nút tạm dừng (trên-phải, chỉ chủ phòng)
            var pause = RoundButton(content, "PauseButton", "btn_pause.png", null, 110, 0);
            Place((RectTransform)pause.transform, Vector2.one, new Vector2(-30, -30), Vector2.one);

            // bảng điểm (trái, giữa chiều dọc)
            var board = Img(content, "Scoreboard", CommonArt + "cont_scoreboard_9slice.png", Color.white, Image.Type.Sliced, 1f);
            var brt = board.rectTransform;
            Place(brt, new Vector2(0, .5f), new Vector2(30, 0), new Vector2(0, .5f)); Size(brt, 300, 40 + 62 * 4);
            Adapt(brt, new Vector2(0, 1), new Vector2(20, -160), null, .8f, new Vector2(0, 1));
            var rows = Node("Rows", brt); Stretch(rows);
            var rv = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            rv.padding = new RectOffset(20, 20, 20, 20); rv.spacing = 8;
            rv.childControlWidth = rv.childControlHeight = true; rv.childForceExpandWidth = true; rv.childForceExpandHeight = false;

            // nút Á (dưới-phải) + gợi ý phím Space
            var aa = Img(content, "AaButton", PlayArt + "btn_aa_normal.png", Color.white);
            var ar = aa.rectTransform;
            Place(ar, new Vector2(1, 0), new Vector2(-160, 180)); Size(ar, 260, 260);
            aa.raycastTarget = true; aa.preserveAspect = true;
            var aaPress = aa.gameObject.AddComponent<PressArea>();
            var key = Node("KeyHint", ar);
            Place(key, new Vector2(.5f, 0), new Vector2(0, -26)); Size(key, 260, 40);
            var keyText = Txt(key, "Text", "phím Space", 28, Color.white, TextAlignmentOptions.Center, true); Stretch(keyText.rectTransform);

            // gợi ý (trên-giữa)
            var hint = Img(content, "Hint", CommonArt + "cont_room_9slice.png", Color.white, Image.Type.Sliced, 1.25f);
            var hr = hint.rectTransform;
            Place(hr, new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(.5f, 1)); Size(hr, 600, 90);
            var hintGroup = hint.gameObject.AddComponent<CanvasGroup>(); hintGroup.blocksRaycasts = false;
            var hintText = Txt(hr, "Text", "", 38, Color.white, TextAlignmentOptions.Center, true); Stretch(hintText.rectTransform, 0, 4, 0, 0);
            Adapt(hr, new Vector2(.5f, 1), new Vector2(0, -150), null, .9f, new Vector2(.5f, 1));

            // thông báo ngắn
            var toast = Img(content, "Toast", CommonArt + "cont_room_9slice.png", Color.white, Image.Type.Sliced, 1.15f);
            var tr = toast.rectTransform; Center(tr, 0, 0, 500, 100);
            var toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.blocksRaycasts = false;
            var toastText = Txt(tr, "Text", "", 42, Color.white, TextAlignmentOptions.Center, true); Stretch(toastText.rectTransform, 0, 4, 0, 0);

            // popup kết quả lượt
            var popup = Node("TurnResult", root); Stretch(popup);
            var pg = popup.gameObject.AddComponent<CanvasGroup>();
            Dim(popup);
            var panel = Img(popup, "Panel", PlayArt + "cont_panel_result_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Center(panel, 0, -20, 1200, 780);
            Adapt(panel, new Vector2(.5f, .5f), new Vector2(0, 0), null, .85f);
            var ribbon = Img(panel, "Ribbon", PlayArt + "cont_ribbon.png", Color.white).rectTransform;
            Center(ribbon, 0, 380, 900, 204); ribbon.GetComponent<Image>().preserveAspect = true;
            var rt = Txt(ribbon, "Title", "Kết quả lượt này", 64, Color.white, TextAlignmentOptions.Center, true);
            Stretch(rt.rectTransform, 150, 50, -150, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                var star = Img(panel, "Sparkle", GameplayArt + "fx_sparkle.png", Color.white);
                Center(star.rectTransform, s * 640, 200, 60, 60); star.preserveAspect = true;
                Wiggle(star, UiWiggle.EMode.Twinkle, .6f, .9f, s * .25f);
            }
            var cols = Node("Columns", panel); Center(cols, 0, 20, 1120, 540);
            var ch = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 30; ch.childAlignment = TextAnchor.MiddleCenter;
            ch.childControlWidth = ch.childControlHeight = false; ch.childForceExpandWidth = ch.childForceExpandHeight = false;
            var nobody = Node("Nobody", panel); Center(nobody, 0, 20, 1100, 540);
            var nb = Img(nobody, "Body", CharArt + "char_boy_idle.png", Color.white);
            Center(nb.rectTransform, 0, 70, 360, 360); nb.preserveAspect = true;
            var nt = Txt(nobody, "Text", "Không ai dính!", 90, Color.white, TextAlignmentOptions.Center, true);
            Center(nt.rectTransform, 0, -190, 1100, 120);
            var ok = Button(p, panel, "OkButton", "OK", BtnYellow, 400, 140, 60);
            Place((RectTransform)ok.transform, new Vector2(.5f, 0), new Vector2(0, -10));

            var ui = root.gameObject.AddComponent<PlayUI>();
            Wire(ui, ("_content", content), ("_popAnimation", false), ("_modeText", mode), ("_pauseButton", pause), ("_aaButton", ar), ("_aaPress", aaPress),
                ("_keyHint", key), ("_hint", hr), ("_hintText", hintText), ("_hintGroup", hintGroup),
                ("_toast", tr), ("_toastText", toastText), ("_toastGroup", toastGroup),
                ("_scoreboard", brt), ("_scoreRows", rows), ("_scoreRowPrefab", p.ScoreRow.GetComponent<ScoreRowView>()),
                ("_result", pg), ("_resultPanel", panel), ("_ribbon", ribbon), ("_columns", cols),
                ("_columnPrefab", p.ResultColumn.GetComponent<ResultColumnView>()), ("_dividerPrefab", p.Divider.GetComponent<Image>()),
                ("_nobody", nobody), ("_nobodyBody", nb), ("_okButton", ok));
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

        const string HelpText =
            "<color=#FFE14D>Cầm súng:</color> bấm (chạm) vào một người để bắn. Có 5 giây, hết giờ súng tự bắn bừa.\n\n" +
            "<color=#FFE14D>Ngồi cạnh người bị bắn:</color> kêu Á thật nhanh trước khi vòng đếm hết, bằng phím <b>Space</b> hoặc nút <b>Á</b> góc dưới phải.\n\n" +
            "<color=#FFE14D>Người bị bắn:</color> im lặng, đừng kêu Á.\n" +
            "<color=#FFE14D>Người khác:</color> không bấm gì.\n\n" +
            "<color=#FFE14D>Điểm:</color> kêu Á đúng và kịp +1. Làm sai (kêu nhầm, kêu chậm) −1. Người bắn được +1 cho mỗi người sai. Ai chạm điểm đích trước là thắng.\n\n" +
            "<color=#FFE14D>Tạm dừng:</color> phím <b>P</b> hoặc <b>Esc</b>, hoặc nút dừng góc trên phải. Một người dừng là cả phòng cùng dừng.";

        /* ---------- màn thắng ---------- */
        static GameObject MakeRankItem()
        {
            var root = Node("RankItem", null);
            Size(root, 360, 76);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
            var bg = Img(root, "Background", OnlineArt + "cont_list_row_9slice.png", Color.white, Image.Type.Sliced, 1f); Stretch(bg.rectTransform);
            var pos = Txt(root, "Position", "1", 34, ListText, TextAlignmentOptions.Center);
            Place(pos.rectTransform, new Vector2(0, .5f), new Vector2(34, 2)); Size(pos.rectTransform, 40, 60);
            var avatar = Img(root, "Avatar", CharArt + "char_boy_avatar.png", Color.white);
            Place(avatar.rectTransform, new Vector2(0, .5f), new Vector2(90, 0)); Size(avatar.rectTransform, 62, 62); avatar.preserveAspect = true;
            var name = Txt(root, "Name", "Tên", 32, ListText, TextAlignmentOptions.MidlineLeft);
            Stretch(name.rectTransform, 128, 0, -70, 0); name.overflowMode = TextOverflowModes.Ellipsis;
            var score = Txt(root, "Score", "0", 34, ListText, TextAlignmentOptions.MidlineRight);
            Stretch(score.rectTransform, 280, 0, -20, 0);
            var v = root.gameObject.AddComponent<RankItemView>();
            Wire(v, ("_background", bg), ("_position", pos), ("_avatar", avatar), ("_name", name), ("_score", score));
            return root.gameObject;
        }

        static GameObject MakeResultUI(Prefabs p)
        {
            var root = Node("ResultUI", null);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            Backdrop(root, "Background", ResultTex + "bg_win.png");
            var content = Node("Content", root); Stretch(content);
            var sun = Img(content, "Sunburst", ResultTex + "fx_rays.png", new Color(1, 1, 1, .8f)).rectTransform;
            Center(sun, 0, -20, 1700, 1700);
            var confetti = Node("Confetti", root); Stretch(confetti);

            var crown = Img(content, "Crown", CommonArt + "ico_crown.png", Color.white).rectTransform;
            Place(crown, new Vector2(.5f, 1), new Vector2(0, -85)); Size(crown, 140, 140); crown.GetComponent<Image>().preserveAspect = true;
            var title = Txt(content, "Title", "Cáo đã thắng!", 140, Color.white, TextAlignmentOptions.Center, true);
            Place(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -235)); Size(title.rectTransform, 1300, 160);
            title.enableAutoSizing = true; title.fontSizeMin = 60; title.fontSizeMax = 140;
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(Hex("#FFE680"), Hex("#FFE680"), Hex("#FFAE1A"), Hex("#FFAE1A"));
            Adapt(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -235), new Vector2(1000, 160));
            RectTransform laurelL = null, laurelR = null;
            for (int s = -1; s <= 1; s += 2)
            {
                var laurel = Img(content, s < 0 ? "LaurelLeft" : "LaurelRight", ResultArt + "fx_laurel.png", Color.white);
                if (s < 0) laurelL = laurel.rectTransform; else laurelR = laurel.rectTransform;
                Place(laurel.rectTransform, new Vector2(.5f, 1), new Vector2(s * 640, -235)); Size(laurel.rectTransform, 150, 224); laurel.preserveAspect = true;
                if (s > 0) laurel.rectTransform.localEulerAngles = new Vector3(0, 180, 0);   // một nhánh, lật ngang cho bên phải
                Adapt(laurel.rectTransform, new Vector2(.5f, 1), new Vector2(s * 450, -420), null, .8f);
            }
            var winner = Node("Winner", content);
            // nhân vật thắng nhỏ lại và đứng thấp để không che chữ "… đã thắng!"
            Place(winner, new Vector2(.5f, 0), new Vector2(0, 320), new Vector2(.5f, FeetY)); Size(winner, 420, 420);
            var body = Img(winner, "Body", CharWinTex + "char_fox_win.png", Color.white); Stretch(body.rectTransform); body.preserveAspect = true;
            var sub = Img(content, "Subtitle", CommonArt + "cont_goal_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Place(sub, new Vector2(.5f, 0), new Vector2(0, 250)); Size(sub, 600, 84);
            var stats = Txt(sub, "Text", "Chạm 15 điểm trước!", 46, BrownText, TextAlignmentOptions.Center); Stretch(stats.rectTransform, 20, 4, -20, 0);

            var again = Button(p, content, "AgainButton", "Chơi lại", BtnYellow, 400, 140, 56, "ico_retry.png");
            Place((RectTransform)again.transform, new Vector2(.5f, 0), new Vector2(-240, 110));
            var menu = Button(p, content, "MenuButton", "Về menu", BtnPurple, 440, 140, 52, "ico_home.png");
            Place((RectTransform)menu.transform, new Vector2(.5f, 0), new Vector2(240, 110));
            Adapt((RectTransform)again.transform, new Vector2(.5f, 0), new Vector2(-230, 110), null, .9f);
            Adapt((RectTransform)menu.transform, new Vector2(.5f, 0), new Vector2(230, 110), null, .9f);

            // bảng xếp hạng (panel tím nhạt bên phải)
            var rank = Img(content, "Ranking", OnlineArt + "cont_picker_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Place(rank, new Vector2(1, .5f), new Vector2(-40, 40), new Vector2(1, .5f)); Size(rank, 440, 720);
            Adapt(rank, new Vector2(.5f, 1), new Vector2(0, -560), new Vector2(440, 720), .75f, new Vector2(.5f, 1));
            var list = Node("RankList", rank); Stretch(list);
            var lv = list.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.padding = new RectOffset(40, 40, 50, 50); lv.spacing = 8;
            lv.childControlWidth = lv.childControlHeight = true; lv.childForceExpandWidth = true; lv.childForceExpandHeight = false;

            var ui = root.gameObject.AddComponent<ResultUI>();
            Wire(ui, ("_content", content), ("_winner", winner), ("_winnerBody", body), ("_title", title), ("_sunburst", sun), ("_crown", crown), ("_laurelLeft", laurelL), ("_laurelRight", laurelR),
                ("_rankList", list), ("_rankItemPrefab", p.RankItem.GetComponent<RankItemView>()), ("_stats", stats), ("_againButton", again), ("_menuButton", menu),
                ("_confettiLayer", confetti), ("_confettiPrefab", p.Confetti.GetComponent<Image>()));
            var so = new SerializedObject(ui);
            var shapes = so.FindProperty("_confettiShapes");
            var names = new[] { "fx_confetti_gold", "fx_confetti_blue", "fx_confetti_green", "fx_confetti_purple", "fx_confetti_red" };
            shapes.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) shapes.GetArrayElementAtIndex(i).objectReferenceValue = Sp(ResultArt + names[i] + ".png");
            so.ApplyModifiedPropertiesWithoutUndo();
            return root.gameObject;
        }
    }
}
