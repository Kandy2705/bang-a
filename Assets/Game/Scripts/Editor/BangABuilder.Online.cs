// Bộ giao diện v2: ô chọn nhân vật, chip.
using Game.Features.Gameplay.UI;
using Game.Foundation.UI.Common;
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
            var check = Img(root, "Check", OnlineArt + "ico_slot_tick.png", Color.white);
            Place(check.rectTransform, new Vector2(1, 0), new Vector2(-14, 14)); Size(check.rectTransform, 46, 46); check.preserveAspect = true;
            check.gameObject.SetActive(false);
            var v = root.gameObject.AddComponent<CharacterItemView>();
            Wire(v, ("_slot", slot), ("_face", face), ("_check", check.gameObject), ("_press", press),
                ("_normal", Sp(OnlineArt + "cont_slot_normal.png")), ("_selected", Sp(OnlineArt + "cont_slot_focus.png")));
            return root.gameObject;
        }
    }
}
