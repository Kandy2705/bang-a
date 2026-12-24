// Dữ liệu của từng trò: hình từng nhân vật, màn chơi Bằng Á, các file MiniGameSO và danh sách trò.
using System.IO;
using System.Linq;
using Game.Features.BangA;
using Game.Features.Gameplay;
using Game.Features.Gameplay.UI;
using Game.Features.Gameplay.Views;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static partial class BangABuilder
    {
        /// <summary>Hình cả người của nhân vật, để rời từng file (không gộp atlas) thì mới nạp riêng từng con được.</summary>
        const string PoseTex = Bundles + "/Gameplay/Arts/Textures/Characters/";
        const string PoseRes = Bundles + "/Gameplay/Resources/Characters/";
        const string BangARes = Bundles + "/MiniGames/BangA/Resources/MiniGames/";
        const string GamesConfig = Bundles + "/Config/MiniGames/";

        static void BuildPoses()
        {
            foreach (var t in Characters)
            {
                var p = LoadOrCreate<CharacterPosesSO>(PoseRes + t.id + ".asset");
                p.Normal = Sp(PoseTex + $"char_{t.id}_idle.png"); p.Yell = Sp(PoseTex + $"char_{t.id}_aa.png");
                EditorUtility.SetDirty(p);

                var g = LoadOrCreate<GunPosesSO>(BangARes + "BangA/Guns/" + t.id + ".asset");
                g.Gun = Sp(PoseTex + $"char_{t.id}_shooter.png");
                g.AimBody = Sp(PoseTex + $"char_{t.id}_aim_body.png"); g.AimGun = Sp(PoseTex + $"char_{t.id}_aim_gun.png"); g.AimHand = Sp(PoseTex + $"char_{t.id}_aim_hand.png");
                g.AimPivot = new Vector2(AimPivots[t.id].x, AimPivots[t.id].y); g.AimAngle = AimPivots[t.id].angle;
                EditorUtility.SetDirty(g);
            }
        }

        /// <summary>Màn chơi Bằng Á: sàn chơi ở dưới, lớp nút và bảng điểm ở trên. Hai phần vẫn là prefab riêng, sửa ở đó.</summary>
        static void BuildBangAScreen()
        {
            var root = Node("BangAScreen", null); Stretch(root);
            RectTransform Part(string path)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root);
                var rt = (RectTransform)go.transform; Stretch(rt);
                return rt;
            }
            var board = Part(GameplayPrefabs + "BoardView.prefab").GetComponent<BoardView>();
            var ui = Part(Bundles + "/UI/PlayUI/Prefabs/PlayUI.prefab").GetComponent<PlayUI>();
            var game = root.gameObject.AddComponent<BangAGame>();
            Wire(game, ("_board", board), ("_playUI", ui));
            SetClips(game, "_bang", "sfx_bang_01", "sfx_bang_02", "sfx_bang_03", "sfx_bang_04", "sfx_bang_pop_01", "sfx_bang_pop_02", "sfx_bang_water_01", "sfx_bang_pang_01");
            SetClips(game, "_aa", Enumerable.Range(1, 10).Select(i => $"sfx_aa_{i:00}").ToArray());
            Save(root.gameObject, BangARes + "BangAScreen.prefab");
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + name + ".wav");

        static void SetClips(Object target, string field, params string[] names)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            var clips = names.Select(Clip).Where(c => c != null).ToArray();
            p.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Tạo file cho từng trò nếu chưa có. File đã có thì giữ nguyên chữ đã sửa trong Unity.</summary>
        static MiniGameCatalogSO BuildMiniGames()
        {
            MiniGameSO Make(string file, int id, string title, bool score, string win, string screen, string help)
            {
                bool isNew = !File.Exists(GamesConfig + file + ".asset");
                var g = LoadOrCreate<MiniGameSO>(GamesConfig + file + ".asset");
                if (!isNew) return g;
                g.Id = id; g.Title = title; g.HasScore = score; g.WinSubtitle = win; g.Help = help; g.SetScreen(screen);
                EditorUtility.SetDirty(g);
                return g;
            }
            var bangA = Make("BangA", NetGame.BangA, "Bằng Á", true, "Chạm {0} điểm trước!", "MiniGames/BangAScreen", BangAHelp);
            var bomb = Make("BombPass", NetGame.BombPass, "Bom chuyền tay", false, "Trụ lại cuối cùng!", "MiniGames/BombPassUI", BombHelp);
            var catalog = LoadOrCreate<MiniGameCatalogSO>(GamesConfig + "MiniGameCatalog.asset");
            foreach (var g in new[] { bangA, bomb }) if (!catalog.Games.Contains(g)) catalog.Games.Add(g);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        const string PauseHelp = "<color=#FFE14D>Tạm dừng:</color> P / Esc (cả phòng cùng dừng).";

        const string BangAHelp =
            "<color=#FFE14D>Cầm súng:</color> chạm một người để bắn.\n" +
            "<color=#FFE14D>Ngồi cạnh người bị bắn:</color> bấm <b>Á</b> (Space) thật nhanh.\n" +
            "<color=#FFE14D>Bị bắn hoặc ngồi xa:</color> im lặng.\n\n" +
            "Đúng <color=#7CFC8A>+1</color>, sai hoặc chậm <color=#FF6B6B>−1</color>.\n" +
            "Người bắn <color=#7CFC8A>+1</color> cho mỗi người sai.\n" +
            "Càng về cuối, thời gian kêu Á càng ngắn.\n\n" + PauseHelp;

        const string BombHelp =
            "<color=#FFE14D>Cầm bom:</color> chạm một người để ném cho họ.\n" +
            "<color=#FFE14D>Bom nổ bất ngờ:</color> đang ở tay ai thì người đó bị loại.\n\n" +
            "Bom đỏ mặt là <color=#FF6B6B>sắp nổ</color>.\n" +
            "Bị loại vẫn xem và nói chuyện được.\n" +
            "Trụ lại cuối cùng là <color=#7CFC8A>thắng</color>.\n\n" + PauseHelp;
    }
}
