// Bộ giao diện v2 (khung tham chiếu 1920×1080): nút, nhân vật, sàn chơi, hiệu ứng.
using System.IO;
using Game.Features.Gameplay.UI;
using Game.Features.Gameplay.Views;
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
        class Prefabs
        {
            public GameObject Button, Chip, CharacterItem, RankItem, Confetti, ScoreRow, ResultColumn, Divider;
            public GameObject PlayUI, PauseUI, ResultUI, OnlineUI, LobbyPlayerItem;
            public GameObject Player, Timer, Board, BangFx, ShoutFx, FloatText, PopStar, FlyGun;
        }

        static readonly Color BrownText = Hex("#5A2D0C");
        static readonly Color ListText = Hex("#3D3577");
        static readonly Color DimColor = new Color(Hex("#1A1530").r, Hex("#1A1530").g, Hex("#1A1530").b, .55f);

        const string BtnYellow = "btn_yellow_normal_9slice.png", BtnPurple = "btn_purple_normal_9slice.png", BtnRed = "btn_red_normal_9slice.png";

        static Prefabs BuildPrefabs()
        {
            var p = new Prefabs();
            p.Button = Save(MakeButton(), Bundles + "/UI/Common/Prefabs/Elements/Button.prefab");

            // gameplay
            p.Player = Save(MakePlayer(), GameplayPrefabs + "PlayerView.prefab");
            p.Timer = Save(MakeTimer(), GameplayPrefabs + "TimerView.prefab");
            p.BangFx = Save(MakeBangFx(), GameplayPrefabs + "Fx/BangFx.prefab");
            p.ShoutFx = Save(MakeShoutFx(), GameplayPrefabs + "Fx/ShoutFx.prefab");
            p.FloatText = Save(MakeFloatText(), GameplayPrefabs + "Fx/FloatText.prefab");
            p.PopStar = Save(MakeFxImage("PopStar", GameplayArt + "fx_sparkle.png", new Vector2(80, 80)), GameplayPrefabs + "Fx/PopStar.prefab");
            p.FlyGun = Save(MakeFxImage("FlyGun", GameplayArt + "gun_blaster.png", new Vector2(150, 96)), GameplayPrefabs + "Fx/FlyGun.prefab");
            p.Board = Save(MakeBoard(p), GameplayPrefabs + "BoardView.prefab");

            // ô chọn và ô nhân vật (phòng chờ)
            p.Chip = Save(MakeChip(p), Bundles + "/UI/SetupUI/Prefabs/Chip.prefab");
            p.CharacterItem = Save(MakeCharacterItem(), Bundles + "/UI/SetupUI/Prefabs/CharacterItem.prefab");

            // trong ván
            p.ScoreRow = Save(MakeScoreRow(), Bundles + "/UI/PlayUI/Prefabs/ScoreRow.prefab");
            p.ResultColumn = Save(MakeResultColumn(), Bundles + "/UI/PlayUI/Prefabs/ResultColumn.prefab");
            p.Divider = Save(MakeFxImage("Divider", PlayArt + "cont_divider.png", new Vector2(12, 400)), Bundles + "/UI/PlayUI/Prefabs/Divider.prefab");
            p.PlayUI = Save(MakePlayUI(p), Bundles + "/UI/PlayUI/Prefabs/PlayUI.prefab");
            p.PauseUI = Save(MakePauseUI(p), Bundles + "/UI/PauseUI/Prefabs/PauseUI.prefab");

            // màn thắng
            p.RankItem = Save(MakeRankItem(), Bundles + "/UI/ResultUI/Prefabs/RankItem.prefab");
            p.Confetti = Save(MakeFxImage("Confetti", ResultArt + "fx_confetti_gold.png", new Vector2(26, 30)), Bundles + "/UI/ResultUI/Prefabs/Confetti.prefab");
            p.ResultUI = Save(MakeResultUI(p), Bundles + "/UI/ResultUI/Resources/UI/ResultUI.prefab");

            // online
            p.LobbyPlayerItem = Save(MakeLobbyPlayerItem(), Bundles + "/UI/OnlineUI/Prefabs/LobbyPlayerItem.prefab");
            p.OnlineUI = Save(MakeOnlineUI(p), Bundles + "/UI/OnlineUI/Prefabs/OnlineUI.prefab");
            return p;
        }

        static GameObject Save(GameObject go, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /* ---------- nút dùng chung: mặt (nền 9 phần + icon trái + chữ) lún khi bấm ---------- */
        static GameObject MakeButton()
        {
            var root = Node("Button", null);
            Size(root, 440, 160);
            var hit = root.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            root.gameObject.AddComponent<PressArea>();
            var face = Node("Face", root); Stretch(face);
            var fill = Img(face, "Fill", CommonArt + BtnYellow, Color.white, Image.Type.Sliced, 1f);
            Stretch(fill.rectTransform);
            var icon = Img(face, "Icon", CommonArt + "ico_play.png", Color.white);
            icon.preserveAspect = true;
            var text = Txt(face, "Label", "Nút", 60, BrownText, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 40, 10, -40, 0);
            text.enableAutoSizing = true; text.fontSizeMin = 20; text.fontSizeMax = 60;
            var btn = root.gameObject.AddComponent<ChunkyButton>();
            Wire(btn, ("_face", face), ("_fill", fill), ("_label", text), ("_press", root.GetComponent<PressArea>()), ("_icon", icon), ("_sink", 6f));
            return root.gameObject;
        }

        /// <summary>Bản sao nút dùng chung. style: tên hình nền (vàng/tím/đỏ). icon: null = không icon.</summary>
        static ChunkyButton Button(Prefabs p, RectTransform parent, string name, string label, string style, float w, float h, float fontSize, string icon = null, float ppu = 1f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p.Button, parent);
            go.name = name;
            var b = go.GetComponent<ChunkyButton>();
            Size((RectTransform)go.transform, w, h);
            var fill = go.transform.Find("Face/Fill").GetComponent<Image>();
            // viền nút Astra cao 144px: nút thấp hơn ~150px thì thu viền lại cho khỏi vỡ góc
            if (ppu <= 1f) ppu = Mathf.Max(1f, 150f / h);
            fill.sprite = Sp(CommonArt + style); fill.pixelsPerUnitMultiplier = ppu;
            bool yellow = style == BtnYellow;
            b.Label.text = label;
            b.Label.fontSize = b.Label.fontSizeMax = fontSize;
            b.Label.color = yellow ? BrownText : Color.white;
            b.Label.fontSharedMaterial = yellow ? _font.material : _outline;
            float pad = Mathf.Max(40, h * .3f);
            if (icon != null)
            {
                float ih = h * .5f;
                b.Icon.sprite = Sp(CommonArt + icon);
                var irt = b.Icon.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0, .5f); irt.pivot = new Vector2(0, .5f);
                irt.sizeDelta = new Vector2(ih, ih); irt.anchoredPosition = new Vector2(pad, 4);
                Stretch(b.Label.rectTransform, pad + ih + 10, 10, -pad, 0);
            }
            else
            {
                b.Icon.gameObject.SetActive(false);
                Stretch(b.Label.rectTransform, pad, 10, -pad, 0);
            }
            return b;
        }

        /// <summary>Nút tròn (hình tròn + icon ở giữa), bấm bằng PressArea.</summary>
        static PressArea RoundButton(RectTransform parent, string name, string bg, string icon, float size, float iconSize)
        {
            var im = Img(parent, name, CommonArt + bg, Color.white);
            im.raycastTarget = true;
            Size(im.rectTransform, size, size);
            if (icon != null) { var ic = Img(im.rectTransform, "Icon", CommonArt + icon, Color.white); Center(ic.rectTransform, 0, 4, iconSize, iconSize); ic.preserveAspect = true; }
            return im.gameObject.AddComponent<PressArea>();
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? new Vector2(.5f, .5f);
            rt.anchoredPosition = pos;
        }

        /// <summary>Thêm vị trí cho màn dọc (giữ vị trí hiện tại cho màn ngang).</summary>
        static void Adapt(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2? size = null, float scale = 1, Vector2? pivot = null)
        {
            // Đọc trước AddComponent: AdaptiveRect [ExecuteAlways] chạy OnEnable ngay khi thêm và có thể ghi đè rect.
            var land = AdaptiveRect.Pose.Of(rt);
            var pv = pivot ?? rt.pivot;
            var sz = size ?? rt.sizeDelta;
            var a = rt.gameObject.AddComponent<AdaptiveRect>();
            a.Landscape = land;
            a.Portrait = new AdaptiveRect.Pose { AnchorMin = anchor, AnchorMax = anchor, Pivot = pv, Position = pos, Size = sz, Scale = scale };
            land.Apply(rt);
        }

        /// <summary>Ảnh nền phủ kín màn, giữ tỉ lệ (Envelope Parent).</summary>
        static Image Backdrop(RectTransform parent, string name, string sprite)
        {
            var im = Img(parent, name, sprite, Color.white);
            Stretch(im.rectTransform);
            im.raycastTarget = true;
            var fit = im.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = im.sprite != null ? im.sprite.rect.width / im.sprite.rect.height : 16f / 9f;
            return im;
        }

        static Image Dim(RectTransform parent)
        {
            var d = Img(parent, "Dim", CommonArt + "cont_dim.png", DimColor);
            Stretch(d.rectTransform); d.raycastTarget = true;
            return d;
        }

        static TMP_Text Title(RectTransform parent, string name, string text, float size, Color color, bool outline = true)
        {
            var t = Txt(parent, name, text, size, color, TextAlignmentOptions.Center, outline);
            return t;
        }

        static TMP_InputField MakeInput(RectTransform parent, string name, string placeholder, int limit, float w, float h)
        {
            var res = new TMP_DefaultControls.Resources { inputField = Sp(OnlineArt + "cont_input_9slice.png") };
            var go = TMP_DefaultControls.CreateInputField(res);
            go.name = name;
            go.transform.SetParent(parent, false);
            Size((RectTransform)go.transform, w, h);
            var input = go.GetComponent<TMP_InputField>();
            var bg = go.GetComponent<Image>();
            bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1; bg.color = Color.white;
            input.characterLimit = limit;
            input.lineType = TMP_InputField.LineType.SingleLine;
            var area = go.transform.Find("Text Area") as RectTransform;
            if (area != null) { area.offsetMin = new Vector2(36, 10); area.offsetMax = new Vector2(-36, -10); }
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
            {
                t.font = _font; t.fontSize = 48; t.color = ListText;
                t.alignment = TextAlignmentOptions.Center;
            }
            if (input.placeholder is TMP_Text ph) { ph.text = placeholder; ph.color = Hex("#A69BE0"); ph.fontStyle = FontStyles.Normal; }
            input.pointSize = 48;
            return input;
        }

        static GameObject MakeFxImage(string name, string sprite, Vector2 size)
        {
            var root = Node(name, null);
            Size(root, size.x, size.y);
            var im = root.gameObject.AddComponent<Image>();
            im.sprite = Sp(sprite); im.raycastTarget = false; im.preserveAspect = true;
            return root.gameObject;
        }

        static void Wiggle(Component c, UiWiggle.EMode mode, float amount, float period, float phase = 0)
        {
            var w = c.gameObject.AddComponent<UiWiggle>();
            w.Mode = mode; w.Amount = amount; w.Period = period; w.Phase = phase;
        }

        /* ---------- nhân vật: gốc ở chân, ba tư thế đổi sprite ---------- */
        static GameObject MakePlayer()
        {
            var root = Node("PlayerView", null);
            Size(root, 300, 300);
            root.pivot = new Vector2(.5f, FeetY);
            var feet = new Vector2(.5f, FeetY);

            var aura = Img(root, "Aura", GameplayArt + "fx_glow_green.png", new Color(1, 1, 1, 0));
            Place(aura.rectTransform, new Vector2(.5f, .5f), Vector2.zero); Size(aura.rectTransform, 315, 315);
            aura.preserveAspect = true;
            var ring = Img(root, "Ring", GameplayArt + "fx_ring_purple.png", Color.white);
            Place(ring.rectTransform, feet, Vector2.zero); Size(ring.rectTransform, 300, 150);
            var target = Img(root, "TargetMark", GameplayArt + "fx_ring_red.png", new Color(1, 1, 1, 0));
            Place(target.rectTransform, feet, Vector2.zero); Size(target.rectTransform, 300, 150);

            var bob = Node("Bob", root); Stretch(bob); bob.pivot = feet;
            var body = Img(bob, "Body", PoseTex + "char_boy_idle.png", Color.white);
            Stretch(body.rectTransform); body.preserveAspect = true;

            var ex = Img(root, "Exclaim", GameplayArt + "fx_marks_yellow.png", new Color(1, 1, 1, 0));
            Place(ex.rectTransform, feet, new Vector2(126, 255)); Size(ex.rectTransform, 96, 96); ex.preserveAspect = true;

            var tag = Node("Tag", root);
            Place(tag, feet, new Vector2(0, -36), new Vector2(.5f, 1)); Size(tag, 285, 44);
            var nameBg = Img(tag, "NameBg", CommonArt + "cont_name_9slice.png", Color.white, Image.Type.Sliced, 1.6f);
            Anchors(nameBg.rectTransform, 0, 0, .8f, 1);
            var name = Txt(nameBg.rectTransform, "Name", "Tên", 30, Color.white, TextAlignmentOptions.Center, true);
            Stretch(name.rectTransform, 10, 0, -10, 0);
            name.overflowMode = TextOverflowModes.Ellipsis;
            var scoreBg = Img(tag, "ScoreBg", CommonArt + "btn_round_yellow_normal.png", Color.white);
            Anchors(scoreBg.rectTransform, .78f, -.25f, 1.02f, 1.25f); scoreBg.preserveAspect = true;
            var score = Txt(scoreBg.rectTransform, "Score", "0", 30, BrownText, TextAlignmentOptions.Center);
            Stretch(score.rectTransform, 0, 4, 0, 0);

            var hit = Img(root, "Hit", null, new Color(0, 0, 0, 0));
            Anchors(hit.rectTransform, .2f, .05f, .8f, .95f);
            hit.raycastTarget = true;
            var press = hit.gameObject.AddComponent<PressArea>();

            var v = root.gameObject.AddComponent<PlayerView>();
            Wire(v, ("_bob", bob), ("_body", body), ("_exclaim", ex), ("_ring", ring), ("_aura", aura), ("_targetMark", target),
                ("_ringSeat", Sp(GameplayArt + "fx_ring_purple.png")), ("_ringMe", Sp(GameplayArt + "fx_ring_blue.png")), ("_ringGold", Sp(GameplayArt + "fx_ring_yellow.png")),
                ("_ringGreen", Sp(GameplayArt + "fx_ring_green.png")), ("_ringRed", Sp(GameplayArt + "fx_ring_red.png")),
                ("_auraGreen", Sp(GameplayArt + "fx_glow_green.png")), ("_auraRed", Sp(GameplayArt + "fx_glow_red.png")),
                ("_tag", tag), ("_name", name), ("_scoreBg", scoreBg.rectTransform), ("_score", score), ("_hit", press));
            return root.gameObject;
        }

        /* ---------- vòng tròn đếm ngược giữa sàn ---------- */
        static GameObject MakeTimer()
        {
            var root = Node("TimerView", null);
            Size(root, 260, 260);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            var disc = Img(root, "Disc", GameplayArt + "timer_disc.png", new Color(Night.r, Night.g, Night.b, .6f));
            Anchors(disc.rectTransform, .08f, .08f, .92f, .92f);
            var back = Img(root, "RingBack", GameplayArt + "timer_ring.png", new Color(1, 1, 1, .18f)); Stretch(back.rectTransform);
            var ring = Img(root, "Progress", GameplayArt + "timer_ring.png", Yellow); Stretch(ring.rectTransform);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            ring.fillAmount = 1;
            var icon = Img(root, "Icon", CommonArt + "ico_clock.png", Color.white);
            Center(icon.rectTransform, 0, 0, 1, 1); icon.gameObject.SetActive(false);
            var num = Txt(root, "Number", "5", 90, Color.white, TextAlignmentOptions.Center, true); Stretch(num.rectTransform);
            var label = Txt(root, "Label", "", 36, Color.white, TextAlignmentOptions.Center, true);
            Center(label.rectTransform, 0, -165, 700, 56);
            var v = root.gameObject.AddComponent<TimerView>();
            Wire(v, ("_group", group), ("_progress", ring), ("_number", num), ("_label", label), ("_icon", icon.rectTransform));
            return root.gameObject;
        }

        /* ---------- hiệu ứng ---------- */
        static GameObject MakeBangFx()
        {
            var root = Node("BangFx", null);
            Size(root, 340, 212);
            var group = root.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var lines = Img(root, "Lines", GameplayArt + "fx_muzzle.png", Color.white);
            Anchors(lines.rectTransform, -.2f, -.2f, 1.2f, 1.2f); lines.preserveAspect = true;
            var word = Img(root, "Word", GameplayArt + "fx_bang.png", Color.white);
            Stretch(word.rectTransform); word.preserveAspect = true;
            var v = root.gameObject.AddComponent<BangFxView>();
            Wire(v, ("_word", word), ("_lines", lines), ("_group", group));
            return root.gameObject;
        }

        static GameObject MakeShoutFx()
        {
            var root = Node("ShoutFx", null);
            Size(root, 170, 170);
            var group = root.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var im = Img(root, "Aa", GameplayArt + "fx_aa_green.png", Color.white); Stretch(im.rectTransform); im.preserveAspect = true;
            var v = root.gameObject.AddComponent<ShoutFxView>();
            Wire(v, ("_image", im), ("_green", Sp(GameplayArt + "fx_aa_green.png")), ("_red", Sp(GameplayArt + "fx_aa_red.png")), ("_group", group));
            return root.gameObject;
        }

        static GameObject MakeFloatText()
        {
            var root = Node("FloatText", null);
            Size(root, 300, 150);
            var group = root.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var t = Txt(root, "Text", "+1", 72, Hex("#3CC35A"), TextAlignmentOptions.Center);
            t.fontSharedMaterial = _outlineWhite;
            Stretch(t.rectTransform);
            var late = Img(root, "Late", GameplayArt + "fx_late.png", Color.white); late.preserveAspect = true;
            Anchors(late.rectTransform, .225f, 0, .775f, 1);
            late.gameObject.SetActive(false);
            var v = root.gameObject.AddComponent<FloatTextView>();
            Wire(v, ("_text", t), ("_group", group), ("_late", late));
            return root.gameObject;
        }

        /* ---------- sàn chơi ---------- */
        static GameObject MakeBoard(Prefabs p)
        {
            var root = Node("BoardView", null);
            Stretch(root);
            var floor = Node("Floor", root); Stretch(floor);
            var players = Node("Players", root); Stretch(players);
            var fx = Node("Fx", root); Stretch(fx);
            var timerGo = (GameObject)PrefabUtility.InstantiatePrefab(p.Timer, root);
            timerGo.name = "Timer";
            var v = root.gameObject.AddComponent<BoardView>();
            Wire(v, ("_floor", floor), ("_players", players), ("_fx", fx), ("_timer", timerGo.GetComponent<TimerView>()),
                ("_playerPrefab", p.Player.GetComponent<PlayerView>()), ("_bangPrefab", p.BangFx.GetComponent<BangFxView>()),
                ("_shoutPrefab", p.ShoutFx.GetComponent<ShoutFxView>()), ("_floatPrefab", p.FloatText.GetComponent<FloatTextView>()),
                ("_popPrefab", p.PopStar.GetComponent<Image>()), ("_flyGunPrefab", p.FlyGun.GetComponent<Image>()),
                ("_room", Sp(GameplayTex + "bg_gameplay.png")),
                ("_tracerSprite", Sp(GameplayArt + "fx_streak.png")), ("_hitSprite", Sp(GameplayArt + "fx_bang_burst.png")), ("_hitRingSprite", Sp(GameplayArt + "fx_ring_red.png")));
            return root.gameObject;
        }
    }
}
