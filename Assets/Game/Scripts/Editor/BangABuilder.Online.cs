// Bộ giao diện v2: màn chính và phòng chờ (OnlineUI), ô chọn nhân vật, dòng người chơi, chip.
using Game.Features.Gameplay.UI;
using Game.Features.Online.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Editor
{
    public static partial class BangABuilder
    {
        static GameObject MakeChip(Prefabs p)
        {
            var holder = Node("tmp", null);
            var chip = Button(p, holder, "Chip", "4", BtnPurple, 160, 80, 34, null, 1.9f);
            var le = chip.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 160; le.preferredHeight = 80;
            chip.transform.SetParent(null, false);
            Object.DestroyImmediate(holder.gameObject);
            return chip.gameObject;
        }

        static GameObject MakeCharacterItem()
        {
            var root = Node("CharacterItem", null);
            Size(root, 140, 140);
            var slot = Img(root, "Slot", OnlineArt + "cont_slot_normal.png", Color.white);
            Stretch(slot.rectTransform); slot.raycastTarget = true;
            var press = root.gameObject.AddComponent<PressArea>();
            var face = Img(root, "Face", CharArt + "char_boy_avatar.png", Color.white);
            Center(face.rectTransform, 0, 2, 112, 112); face.preserveAspect = true;
            var taken = Img(root, "Taken", OnlineArt + "cont_slot_taken_9slice.png", Color.white, Image.Type.Sliced, 1.2f);
            Stretch(taken.rectTransform, 8, 8, -8, -8); taken.gameObject.SetActive(false);
            var check = Img(root, "Check", OnlineArt + "ico_slot_tick.png", Color.white);
            Place(check.rectTransform, new Vector2(1, 0), new Vector2(-14, 14)); Size(check.rectTransform, 46, 46); check.preserveAspect = true;
            check.gameObject.SetActive(false);
            var v = root.gameObject.AddComponent<CharacterItemView>();
            Wire(v, ("_slot", slot), ("_face", face), ("_check", check.gameObject), ("_takenCover", taken.gameObject), ("_press", press),
                ("_normal", Sp(OnlineArt + "cont_slot_normal.png")), ("_selected", Sp(OnlineArt + "cont_slot_focus.png")));
            return root.gameObject;
        }

        const int ListRowH = 88, ListPad = 26;   // khớp với OnlineUI: chiều cao khung = 2*ListPad + 8 + ListRowH*n

        static GameObject MakeLobbyPlayerItem()
        {
            // Theo ảnh mẫu: dòng phẳng trên nền kem, ảnh đầu (chủ phòng: vương miện) + tên, gạch mảnh giữa các dòng.
            var root = Node("LobbyPlayerItem", null);
            Size(root, 360, ListRowH);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = ListRowH;
            var bg = Img(root, "Background", OnlineArt + "cont_list_row_9slice.png", Color.clear, Image.Type.Sliced, 1f); Stretch(bg.rectTransform, -10, 4, 10, -4);
            var divider = Img(root, "Divider", null, new Color(ListText.r, ListText.g, ListText.b, .14f));
            Place(divider.rectTransform, new Vector2(.5f, 1), Vector2.zero); Size(divider.rectTransform, 340, 3);
            divider.rectTransform.anchorMin = new Vector2(0, 1); divider.rectTransform.anchorMax = new Vector2(1, 1); divider.rectTransform.sizeDelta = new Vector2(0, 3);
            var face = Img(root, "Face", CharArt + "char_boy_avatar.png", Color.white);
            Place(face.rectTransform, new Vector2(0, .5f), new Vector2(34, 0)); Size(face.rectTransform, 64, 64); face.preserveAspect = true;
            var crown = Img(root, "Crown", CommonArt + "ico_crown.png", Color.white);
            Place(crown.rectTransform, new Vector2(0, .5f), new Vector2(34, 2)); Size(crown.rectTransform, 60, 60); crown.preserveAspect = true;
            var name = Txt(root, "Name", "Bạn", 42, ListText, TextAlignmentOptions.MidlineLeft);
            Stretch(name.rectTransform, 84, 0, -64, 0); name.overflowMode = TextOverflowModes.Ellipsis;
            name.enableAutoSizing = true; name.fontSizeMin = 26; name.fontSizeMax = 42; name.fontStyle = FontStyles.Bold;
            var tag = Txt(root, "Tag", "", 26, ListText, TextAlignmentOptions.MidlineRight);
            Stretch(tag.rectTransform, 220, 0, -4, 0);
            var v = root.gameObject.AddComponent<LobbyPlayerItemView>();
            Wire(v, ("_bg", bg), ("_face", face), ("_name", name), ("_tag", tag), ("_crown", crown.gameObject), ("_divider", divider.gameObject));
            return root.gameObject;
        }

        /// <summary>Popup: con 0 là lớp tối, con 1 là panel (OnlineUI dựa vào thứ tự này để làm hiệu ứng).</summary>
        static RectTransform Popup(RectTransform parent, string name, string panelSprite, float w, float h, string title, out PressArea close)
        {
            var root = Node(name, parent); Stretch(root);
            Dim(root);
            var panel = Img(root, "Panel", panelSprite, Color.white, Image.Type.Sliced, 1f).rectTransform;
            Center(panel, 0, 0, w, h);
            var t = Txt(panel, "Title", title, 60, panelSprite.Contains("cream") ? ListText : Color.white, TextAlignmentOptions.Center, !panelSprite.Contains("cream"));
            Place(t.rectTransform, new Vector2(.5f, 1), new Vector2(0, -80)); Size(t.rectTransform, w - 200, 90);
            close = RoundButton(panel, "CloseButton", "btn_close.png", null, 110, 0);
            Place((RectTransform)close.transform, Vector2.one, new Vector2(-18, -18));
            return panel;
        }

        static TMP_Text Body(RectTransform parent, string name, string text, float size, Color color, float y, float w, float h)
        {
            var t = Txt(parent, name, text, size, color, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            Center(t.rectTransform, 0, y, w, h);
            return t;
        }

        static GameObject MakeOnlineUI(Prefabs p)
        {
            var root = Node("OnlineUI", null);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            var content = Node("Content", root); Stretch(content);

            /* ===== màn chính ===== */
            var connect = Node("ConnectPanel", content); Stretch(connect);
            Backdrop(connect, "Background", OnlineTex + "bg_home.png");

            // nhóm nhân vật trang trí (dưới-trái), nhún lệch nhịp
            var crew = Node("Crew", connect);
            Place(crew, Vector2.zero, new Vector2(40, 0), Vector2.zero); Size(crew, 1150, 640);
            Adapt(crew, new Vector2(.5f, 0), new Vector2(0, 0), null, .78f, new Vector2(.5f, 0));
            void Member(string sprite, float x, float w, float phase)
            {
                bool mascot = sprite == "char_fox_mascot";   // Cáo giơ súng: hình riêng 856×1024, chân sát mép dưới
                var im = Img(crew, sprite, (mascot ? OnlineArt : CharArt) + sprite + ".png", Color.white);
                Place(im.rectTransform, Vector2.zero, new Vector2(x, 0), new Vector2(.5f, mascot ? 0 : FeetY)); Size(im.rectTransform, mascot ? w * 856f / 1024f : w, w);
                im.rectTransform.anchoredPosition = new Vector2(x, mascot ? -10 : w * FeetY - 10);
                im.preserveAspect = true;
                Wiggle(im, UiWiggle.EMode.Bob, .03f, 1.2f, phase);
            }
            Member("char_bunny_aa", 330, 400, .3f);
            Member("char_cat_aa", 820, 440, .6f);
            Member("char_bear_aa", 150, 400, .1f);
            Member("char_penguin_aa", 1030, 380, .8f);
            Member("char_fox_mascot", 570, 600, 0);
            var exc = Img(crew, "Exclaim", GameplayArt + "fx_marks_yellow.png", Color.white);
            Place(exc.rectTransform, Vector2.zero, new Vector2(880, 520)); Size(exc.rectTransform, 110, 110); exc.preserveAspect = true;
            Wiggle(exc, UiWiggle.EMode.Twinkle, .5f, .8f);
            for (int i = 0; i < 3; i++)
            {
                var st = Img(crew, "Sparkle", GameplayArt + "fx_sparkle.png", Color.white);
                Place(st.rectTransform, Vector2.zero, new Vector2(new[] { 90, 460, 1080 }[i], new[] { 520, 600, 440 }[i])); Size(st.rectTransform, 60, 60); st.preserveAspect = true;
                Wiggle(st, UiWiggle.EMode.Twinkle, .7f, 1f, i * .33f);
            }

            // logo (trên-trái), lắc nhẹ
            var logo = Img(connect, "Logo", OnlineArt + "logo_bang_a.png", Color.white).rectTransform;
            Place(logo, new Vector2(0, 1), new Vector2(640, -190)); Size(logo, 1000, 330); logo.GetComponent<Image>().preserveAspect = true;
            Adapt(logo, new Vector2(.5f, 1), new Vector2(0, -260), new Vector2(1000, 330), .9f);

            var settingsBtn = RoundButton(connect, "SettingsButton", "btn_settings.png", null, 110, 0);
            Place((RectTransform)settingsBtn.transform, Vector2.one, new Vector2(-210, -100));
            var helpBtn = RoundButton(connect, "HelpButton", "btn_help.png", null, 110, 0);
            Place((RectTransform)helpBtn.transform, Vector2.one, new Vector2(-80, -100));

            // cột thao tác (phải): tên, Tạo phòng, Vào phòng, trạng thái
            var actions = Node("Actions", connect);
            Place(actions, new Vector2(1, .5f), new Vector2(-260, 20)); Size(actions, 600, 700);
            Adapt(actions, new Vector2(.5f, .5f), new Vector2(0, 60), null, 1f);
            var nameInput = MakeInput(actions, "NameInput", "Tên của bạn", 14, 440, 100);
            Center((RectTransform)nameInput.transform, 0, 210, 440, 100);
            var create = Button(p, actions, "CreateButton", "Tạo phòng", BtnYellow, 440, 160, 64, "ico_crown.png");
            Center((RectTransform)create.transform, 0, 40, 440, 160);
            var joinOpen = Button(p, actions, "JoinOpenButton", "Vào phòng", BtnPurple, 440, 160, 64, "ico_join.png");
            Center((RectTransform)joinOpen.transform, 0, -160, 440, 160);
            var status = Body(actions, "Status", "", 32, Color.white, -300, 600, 100);
            status.fontSharedMaterial = _outline;

            /* ===== phòng chờ ===== */
            var lobby = Node("LobbyPanel", content); Stretch(lobby);
            Backdrop(lobby, "Background", OnlineTex + "bg_lobby.png");
            var back = RoundButton(lobby, "BackButton", "btn_back.png", null, 120, 0);
            Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(100, -90));

            var codePill = Img(lobby, "CodePill", CommonArt + "cont_room_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Place(codePill, new Vector2(.5f, 1), new Vector2(0, -95)); Size(codePill, 640, 110);
            Adapt(codePill, new Vector2(.5f, 1), new Vector2(60, -95), null, .9f);
            var hostCrown = Img(codePill, "Crown", CommonArt + "ico_crown.png", Color.white);
            Center(hostCrown.rectTransform, -255, 4, 64, 64); hostCrown.preserveAspect = true;
            var codeLabel = Txt(codePill, "CodeLabel", "Phòng: A7K2", 64, Color.white, TextAlignmentOptions.Center, true);
            Stretch(codeLabel.rectTransform, 90, 6, -90, 0);
            var copy = Img(codePill, "CopyButton", CommonArt + "ico_copy.png", Color.white);
            Center(copy.rectTransform, 260, 4, 64, 64); copy.preserveAspect = true; copy.raycastTarget = true;
            var copyPress = copy.gameObject.AddComponent<PressArea>();

            var playersPill = Img(lobby, "PlayersPill", CommonArt + "cont_players_9slice.png", Color.white, Image.Type.Sliced, 1.1f).rectTransform;
            Place(playersPill, Vector2.one, new Vector2(-170, -95)); Size(playersPill, 260, 100);
            Adapt(playersPill, Vector2.one, new Vector2(-150, -230), null, .9f);
            var pi = Img(playersPill, "Icon", CommonArt + "ico_players.png", Color.white); Center(pi.rectTransform, -70, 2, 56, 56); pi.preserveAspect = true;
            var playersLabel = Txt(playersPill, "PlayersLabel", "3 / 8", 54, Color.white, TextAlignmentOptions.Center, true);
            Stretch(playersLabel.rectTransform, 90, 6, -20, 0);
            var hostOpen = RoundButton(lobby, "RulesButton", "btn_settings.png", null, 100, 0);
            Place((RectTransform)hostOpen.transform, Vector2.one, new Vector2(-370, -95));
            Adapt((RectTransform)hostOpen.transform, Vector2.one, new Vector2(-340, -230), null, .9f);

            // khung chọn nhân vật
            var chars = Img(lobby, "CharacterPanel", OnlineArt + "cont_picker_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Center(chars, -190, 70, 1300, 560);
            Adapt(chars, new Vector2(.5f, .5f), new Vector2(0, 360), null, .8f);
            var tag = Img(chars, "Tag", CommonArt + "cont_tag_9slice.png", Color.white, Image.Type.Sliced, 1.05f).rectTransform;
            Center(tag, 0, 280, 340, 76);
            var tagText = Txt(tag, "Text", "Chọn nhân vật", 40, Color.white, TextAlignmentOptions.Center, true); Stretch(tagText.rectTransform, 0, 4, 0, 0);
            var grid = Node("Characters", chars); Center(grid, 0, -20, 1200, 340);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(140, 140); gl.spacing = new Vector2(12, 16);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 8;
            gl.childAlignment = TextAnchor.MiddleCenter;
            var lockSlot = Img(grid, "Locked", OnlineArt + "cont_slot_locked.png", Color.white).rectTransform;   // ổ khoá vẽ sẵn trong hình

            // danh sách người chơi (phải)
            var listPanel = Img(lobby, "PlayerListPanel", CommonArt + "cont_cream_9slice.png", Color.white, Image.Type.Sliced, 1f).rectTransform;
            Place(listPanel, Vector2.one, new Vector2(-40, -170), Vector2.one); Size(listPanel, 420, ListPad * 2 + ListRowH * 3);
            Adapt(listPanel, new Vector2(.5f, .5f), new Vector2(0, 100), null, .85f, new Vector2(.5f, 1));
            var list = Node("PlayerList", listPanel); Stretch(list);
            var lv = list.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.padding = new RectOffset(30, 30, ListPad, ListPad + 8); lv.spacing = 0;   // +8: viền dày phía dưới của khung kem
            lv.childControlWidth = lv.childControlHeight = true; lv.childForceExpandWidth = true; lv.childForceExpandHeight = false;

            // nút Bắt đầu + trạng thái
            var start = Button(p, lobby, "StartButton", "Bắt đầu", BtnYellow, 420, 150, 64, "ico_play.png");
            Place((RectTransform)start.transform, new Vector2(.5f, 0), new Vector2(-190, 110));
            Adapt((RectTransform)start.transform, new Vector2(.5f, 0), new Vector2(0, 140), null, 1f);
            var lobbyStatus = Txt(lobby, "LobbyStatus", "", 34, Color.white, TextAlignmentOptions.Center, true);
            Place(lobbyStatus.rectTransform, new Vector2(.5f, 0), new Vector2(-190, 225)); Size(lobbyStatus.rectTransform, 900, 50);
            Adapt(lobbyStatus.rectTransform, new Vector2(.5f, 0), new Vector2(0, 260), new Vector2(900, 50));
            var serverHint = Txt(lobby, "ServerHint", "", 28, Color.white, TextAlignmentOptions.BottomRight, true);
            Place(serverHint.rectTransform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(1, 0)); Size(serverHint.rectTransform, 700, 40);
            Adapt(serverHint.rectTransform, new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(900, 40), 1f, new Vector2(.5f, 0));
            var toast = Img(lobby, "Toast", CommonArt + "cont_room_9slice.png", Color.white, Image.Type.Sliced, 1.25f).rectTransform;
            Place(toast, new Vector2(.5f, 1), new Vector2(0, -230)); Size(toast, 420, 90);
            var toastText = Txt(toast, "Text", "", 40, Color.white, TextAlignmentOptions.Center, true); Stretch(toastText.rectTransform, 0, 4, 0, 0);

            // luật của chủ phòng (popup mở từ nút bánh răng)
            var host = Popup(lobby, "RulesPopup", OnlineArt + "cont_picker_9slice.png", 1000, 600, "Luật chơi", out var hostClose);
            RectTransform ChipRow(string label, float y)
            {
                var l = Txt(host, label, label, 40, ListText, TextAlignmentOptions.MidlineLeft);
                Center(l.rectTransform, -300, y, 280, 80);
                var r = Node(label + "Chips", host); Center(r, 150, y, 600, 80);
                var hl = r.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.spacing = 12; hl.childAlignment = TextAnchor.MiddleLeft;
                hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = false;
                return r;
            }
            var fills = ChipRow("Số người", 120);
            var levels = ChipRow("Độ khó bot", 0);
            var wins = ChipRow("Chơi tới", -120);
            lobby.gameObject.SetActive(false);

            /* ===== popup màn chính ===== */
            var joinPanel = Popup(connect, "JoinPopup", CommonArt + "cont_cream_9slice.png", 760, 520, "Vào phòng", out var joinClose);
            var codeInput = MakeInput(joinPanel, "CodeInput", "Mã phòng (4 ký tự)", 4, 600, 100);
            Center((RectTransform)codeInput.transform, 0, 50, 600, 100);
            codeInput.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
            var joinStatus = Body(joinPanel, "Status", "", 30, ListText, -40, 640, 60);
            var join = Button(p, joinPanel, "JoinButton", "Vào phòng", BtnYellow, 400, 130, 56);
            Center((RectTransform)join.transform, 0, -160, 400, 130);

            var setPanel = Popup(connect, "SettingsPopup", CommonArt + "cont_cream_9slice.png", 760, 500, "Cài đặt", out var setClose);
            Body(setPanel, "Label", "Máy chủ", 40, ListText, 70, 600, 60);
            var serverInput = MakeInput(setPanel, "ServerInput", "localhost", 80, 600, 100);
            Center((RectTransform)serverInput.transform, 0, -20, 600, 100);
            Body(setPanel, "Hint", "Chơi trên máy này: để <b>localhost</b>.\nMáy khác cùng Wi-Fi: nhập IP chủ phòng.", 28, ListText, -150, 640, 100);

            var helpPanel = Popup(connect, "HelpPopup", CommonArt + "cont_cream_9slice.png", 900, 640, "Cách chơi", out var helpClose);
            Body(helpPanel, "Text",
                "Người cầm súng chọn một người để bắn.\nHai người ngồi <b>ngay cạnh</b> người bị bắn phải bấm <b>Á!</b> thật nhanh.\nNgười bị bắn mà kêu Á, hoặc ai bấm nhầm, bấm chậm: bị trừ điểm.\nAi chạm đủ điểm trước thì thắng!",
                34, ListText, -40, 780, 420);

            var ui = root.gameObject.AddComponent<OnlineUI>();
            Wire(ui, ("_content", content),
                ("_connectPanel", connect.gameObject), ("_logo", logo), ("_nameInput", nameInput), ("_createButton", create), ("_joinOpenButton", joinOpen),
                ("_settingsButton", settingsBtn), ("_helpButton", helpBtn), ("_status", status),
                ("_joinPopup", joinPanel.parent.gameObject), ("_codeInput", codeInput), ("_joinButton", join), ("_joinClose", joinClose), ("_joinStatus", joinStatus),
                ("_settingsPopup", setPanel.parent.gameObject), ("_serverInput", serverInput), ("_settingsClose", setClose),
                ("_helpPopup", helpPanel.parent.gameObject), ("_helpClose", helpClose),
                ("_lobbyPanel", lobby.gameObject), ("_backButton", back), ("_codeLabel", codeLabel), ("_hostCrown", hostCrown.gameObject), ("_copyButton", copyPress),
                ("_playersLabel", playersLabel), ("_playerListPanel", listPanel), ("_playerList", list), ("_playerItemPrefab", p.LobbyPlayerItem.GetComponent<LobbyPlayerItemView>()),
                ("_characterRow", grid), ("_lockSlot", lockSlot), ("_characterItemPrefab", p.CharacterItem.GetComponent<CharacterItemView>()),
                ("_hostPanel", host.parent.gameObject), ("_hostOpenButton", hostOpen), ("_hostClose", hostClose),
                ("_fillRow", fills), ("_levelRow", levels), ("_winRow", wins), ("_chipPrefab", p.Chip.GetComponent<ChunkyButton>()),
                ("_chipOn", Sp(CommonArt + BtnYellow)), ("_chipOff", Sp(CommonArt + BtnPurple)),
                ("_startButton", start), ("_lobbyStatus", lobbyStatus), ("_serverHint", serverHint), ("_toast", toast), ("_toastText", toastText));
            Wire(ui, ("_popAnimation", false));
            return root.gameObject;
        }
    }
}
