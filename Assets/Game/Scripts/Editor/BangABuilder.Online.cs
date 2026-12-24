// Bộ giao diện v2: ô chọn nhân vật, dòng người chơi, chip.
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
    }
}
