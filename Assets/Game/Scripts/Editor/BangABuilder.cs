// Dựng toàn bộ asset của Bằng Á từ hình và âm thanh trong Assets/Game/Bundles:
// cài đặt import hình, font TextMeshPro, Sprite Atlas, các ScriptableObject cấu hình,
// toàn bộ prefab UI và gameplay, và scene Bundles/Scenes/Gameplay.unity.
// Menu: Bằng Á > Dựng lại toàn bộ. Lần đầu mở project nó tự chạy nếu chưa có scene Gameplay.
// Chạy lại bao nhiêu lần cũng được: prefab và cấu hình được ghi đè theo code bên dưới.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Features.Gameplay;
using Game.Features.Gameplay.UI;
using Game.Features.Gameplay.Views;
using Game.Features.Online.UI;
using Game.Foundation.Audio;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Editor
{
    [InitializeOnLoad]
    public static partial class BangABuilder
    {
        /* ---------- đường dẫn ---------- */
        public const string Bundles = "Assets/Game/Bundles";
        public const string ScenePath = Bundles + "/Scenes/Gameplay.unity";
        const string GameplayArt = Bundles + "/Gameplay/Arts/Atlas/Gameplay/";
        const string BoardArt = Bundles + "/Gameplay/Arts/Atlas/Board/";
        const string CharArt = Bundles + "/Gameplay/Arts/Atlas/Characters/";
        const string MusicDir = Bundles + "/Audio/Music/";
        const string CommonArt = Bundles + "/UI/Common/Arts/Common/";
        const string PlayArt = Bundles + "/UI/PlayUI/Arts/Atlas/PlayUI/";
        const string ResultArt = Bundles + "/UI/ResultUI/Arts/Atlas/ResultUI/";
        const string ResultTex = Bundles + "/UI/ResultUI/Arts/Textures/";
        const string OnlineArt = Bundles + "/UI/OnlineUI/Arts/Atlas/OnlineUI/";
        const string OnlineTex = Bundles + "/UI/OnlineUI/Arts/Textures/";
        const string GameplayTex = Bundles + "/Gameplay/Arts/Textures/";
        /// <summary>Tư thế thắng 1024² để ngoài atlas nhân vật cho atlas khỏi quá 4096.</summary>
        const string CharWinTex = Bundles + "/Gameplay/Arts/Textures/Characters/";
        /// <summary>Điểm chân trong khung hình nhân vật (8px trên 512px, tính từ dưới lên).</summary>
        const float FeetY = .015625f;
        const string FontShadowPath = Bundles + "/Fonts/Baloo2-ExtraBold SDF Shadow.mat";
        const string FontWhiteOutlinePath = Bundles + "/Fonts/Baloo2-ExtraBold SDF Outline White.mat";
        const string FontTtf = Bundles + "/Fonts/Origin/Baloo2-ExtraBold.ttf";
        const string FontAssetPath = Bundles + "/Fonts/Baloo2-ExtraBold SDF.asset";
        const string FontOutlinePath = Bundles + "/Fonts/Baloo2-ExtraBold SDF Outline.mat";
        const string GameplayPrefabs = Bundles + "/Gameplay/Prefabs/";
        const string SfxDir = Bundles + "/Audio/SFX/";

        /* ---------- màu ---------- */
        static readonly Color Ink = Hex("#3A2530");
        static readonly Color Night = Hex("#0a1838");
        static readonly Color Yellow = Hex("#FFE14D");
        static readonly Color Pink = Hex("#FF8FAB");
        static readonly Color Green = Hex("#5BE08A");
        static readonly Color Cream = Hex("#FFF8EC");

        const string AutoKey = "BangA.AutoBuildTried";
        /// <summary>Tăng số này mỗi khi prefab/scene đổi cấu trúc: mở project lên sẽ tự dựng lại.</summary>
        const int BuildVersion = 14;
        const string VersionFile = Bundles + "/Config/BuildVersion.txt";

        static TMP_FontAsset _font;
        static Material _outline, _shadow, _outlineWhite;

        static BangABuilder()
        {
            EditorApplication.delayCall += AutoBuild;
            // đang Play lúc code đổi: đợi thoát Play rồi dựng
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += AutoBuild; };
        }

        static void AutoBuild()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            // Chỉ tự dựng khi chưa có scene. Đã có rồi thì KHÔNG tự dựng lại nữa, để giữ những chỗ bạn chỉnh tay
            // trong Unity. Muốn dựng lại thì chạy menu Bằng Á > Dựng lại toàn bộ (sẽ ghi đè prefab và scene).
            bool upToDate = File.Exists(ScenePath);
            string key = AutoKey + BuildVersion;   // mỗi phiên bản chỉ tự dựng một lần
            if (upToDate || SessionState.GetBool(key, false)) return;
            SessionState.SetBool(key, true);
            Debug.Log("[Bằng Á] Prefab và scene chưa có hoặc đã cũ, đang dựng lại…");
            BuildAll();
            // scene đang mở là Gameplay cũ thì mở lại bản mới
            if (EditorSceneManager.GetActiveScene().path == ScenePath && File.Exists(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Bằng Á/Dựng lại toàn bộ (prefab, atlas, scene)", priority = 0)]
        public static void BuildAll()
        {
            // Đã có scene: hỏi trước, và chép bản hiện tại ra Backups/ để chỗ chỉnh tay không mất hẳn.
            if (File.Exists(ScenePath) && !_confirmed)
            {
                if (!EditorUtility.DisplayDialog("Bằng Á: dựng lại toàn bộ?",
                    "Thao tác này ghi đè mọi prefab UI, gameplay và scene Gameplay bằng bản dựng từ code.\n" +
                    "Những chỗ bạn chỉnh tay trong Unity sẽ bị thay.\n\n" +
                    "Bản hiện tại sẽ được chép vào thư mục Backups/ cạnh thư mục Assets trước khi dựng.",
                    "Sao lưu rồi dựng lại", "Huỷ")) return;
                BackupCurrent();
            }
            _confirmed = true;
            try { BuildAllInner(); } finally { _confirmed = false; }
        }

        static bool _confirmed;

        /// <summary>Chép mọi prefab, scene và cấu hình trong Bundles ra Backups/BuildAll_ngày_giờ (ngoài Assets).</summary>
        public static string BackupCurrent()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var dst = Path.Combine(root, "Backups", "BuildAll_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            var src = Path.Combine(root, Bundles);
            int n = 0;
            foreach (var f in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".prefab" && ext != ".unity" && ext != ".asset" && ext != ".meta" && ext != ".spriteatlasv2" && ext != ".mat") continue;
                if (ext == ".meta" && !(f.EndsWith(".prefab.meta") || f.EndsWith(".unity.meta"))) continue;
                var to = Path.Combine(dst, Path.GetRelativePath(root, f));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(f, to, true);
                n++;
            }
            Debug.Log($"[Bằng Á] Đã sao lưu {n} file prefab/scene/cấu hình vào {dst}");
            return dst;
        }

        static void BuildAllInner()
        {
            if (!EnsureTmpEssentials(BuildAll)) return;
            try
            {
                AssetDatabase.StartAssetEditing();
                ConfigureTextures();
                ConfigureAudio();
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();

            BuildFont();
            BuildAtlases();
            var prefabs = BuildPrefabs();
            var cfg = BuildConfigs(prefabs);
            AssetDatabase.SaveAssets();
            BuildScene(prefabs, cfg);
            AssetDatabase.SaveAssets();
            if (File.Exists(ScenePath))
            {
                File.WriteAllText(VersionFile, BuildVersion.ToString());
                AssetDatabase.ImportAsset(VersionFile);
            }
            Debug.Log("[Bằng Á] Đã dựng xong. Mở " + ScenePath + " rồi bấm Play.");
        }

        [MenuItem("Bằng Á/Mở scene Gameplay", priority = 20)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { BuildAll(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        /* =====================================================================
         * 1. TextMeshPro Essentials
         * ===================================================================*/
        static bool EnsureTmpEssentials(Action then)
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json")
                       ?? UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.textmeshpro/package.json");
            string pkg = info == null ? null : Directory.GetFiles(info.resolvedPath, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories).FirstOrDefault();
            if (pkg == null)
            {
                Debug.LogError("[Bằng Á] Không tìm thấy TMP Essential Resources. Vào Window > TextMeshPro > Import TMP Essential Resources rồi chạy lại menu Bằng Á.");
                return false;
            }
            void Done(string name)
            {
                AssetDatabase.importPackageCompleted -= Done;
                AssetDatabase.Refresh();
                EditorApplication.delayCall += () => then();
            }
            AssetDatabase.importPackageCompleted += Done;
            Debug.Log("[Bằng Á] Đang nhập TMP Essential Resources…");
            AssetDatabase.ImportPackage(pkg, false);
            return false;
        }

        /* =====================================================================
         * 2. Cài đặt import hình (giống quy ước của Solitaire)
         * ===================================================================*/
        static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Bundles }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                var file = Path.GetFileNameWithoutExtension(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100;
                ti.filterMode = FilterMode.Bilinear;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 2048;
                ti.wrapMode = file == "bg_floor_tile" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                ti.textureCompression = path.Contains("/Arts/Textures/") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                var st = new TextureImporterSettings();
                ti.ReadTextureSettings(st);
                st.spriteMeshType = file.EndsWith("_aim_gun") || file.EndsWith("_aim_hand") ? SpriteMeshType.Tight : SpriteMeshType.FullRect;   // hai lớp này phần lớn là trống: Tight để atlas cắt bớt
                // tư thế nhân vật: gốc ở chân để đứng đúng trên vòng dưới chân
                bool pose = file.StartsWith("char_") && (file.EndsWith("_idle") || file.EndsWith("_shooter") || file.Contains("_aim_") || file.EndsWith("_aa") || file.EndsWith("_win"));
                st.spriteAlignment = (int)(pose ? SpriteAlignment.Custom : SpriteAlignment.Center);
                st.spritePivot = pose ? new Vector2(.5f, FeetY) : new Vector2(.5f, .5f);
                ti.SetTextureSettings(st);
                ti.spriteBorder = BorderOf(file, ti.spriteBorder);
                ti.SaveAndReimport();
            }
        }

        /// <summary>Nhạc nền phát dạng stream (nén Vorbis); hiệu ứng ngắn giải nén sẵn để bấm là kêu ngay.</summary>
        static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Bundles + "/Audio" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter ai)) continue;
                bool music = path.Contains("/Music/");
                var st = ai.defaultSampleSettings;
                st.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                st.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                st.quality = music ? .6f : 1f;
                ai.defaultSampleSettings = st;
                ai.forceToMono = !music;
                ai.loadInBackground = music;
                ai.SaveAndReimport();
            }
        }

        /// <summary>Viền 9-slice (trái, dưới, phải, trên) theo tên hình.</summary>
        static Vector4 BorderOf(string file, Vector4 current)
        {
            switch (file)
            {
                // bộ hình Astra (giữ đúng viền ghi trong .meta gốc)
                case "btn_yellow_normal_9slice": case "btn_purple_normal_9slice": case "btn_red_normal_9slice": return new Vector4(68, 80, 68, 64);
                case "btn_yellow_pressed_9slice": case "btn_purple_pressed_9slice": case "btn_red_pressed_9slice": return new Vector4(68, 78, 68, 76);
                case "cont_cream_9slice": case "cont_panel_result_9slice": return new Vector4(72, 88, 72, 72);
                case "cont_navy_9slice": return new Vector4(64, 64, 64, 64);
                case "cont_room_9slice": case "cont_players_9slice": case "cont_timer_9slice": return new Vector4(60, 54, 60, 54);
                case "cont_tag_9slice": return new Vector4(42, 38, 42, 38);
                case "cont_name_9slice": return new Vector4(36, 32, 36, 32);
                case "cont_goal_9slice": return new Vector4(36, 36, 36, 36);
                case "cont_scoreboard_9slice": return new Vector4(40, 40, 40, 40);
                case "cont_picker_9slice": return new Vector4(60, 68, 60, 60);
                case "btn_yellow_9slice": case "btn_purple_9slice": case "btn_red_9slice": case "btn_green_9slice": return new Vector4(48, 52, 48, 40);
                case "cont_panel_cream_9slice": return new Vector4(64, 72, 64, 64);
                case "cont_panel_navy_9slice": case "cont_panel_lavender_9slice": return new Vector4(60, 68, 60, 60);
                case "cont_pill_dark_9slice": return new Vector4(40, 38, 40, 38);
                case "cont_tag_dark_9slice": return new Vector4(28, 26, 28, 26);
                case "cont_name_tag_9slice": return new Vector4(22, 20, 22, 20);
                case "cont_slot_9slice": case "cont_slot_selected_9slice": case "cont_slot_locked_9slice": case "cont_slot_taken_9slice":
                case "cont_input_9slice": return new Vector4(32, 32, 32, 32);
                case "cont_list_row_9slice": return new Vector4(24, 24, 24, 24);
                case "cont_score_row_me_9slice": return new Vector4(18, 18, 18, 18);
                case "cont_subtitle_cream_9slice": return new Vector4(28, 28, 28, 28);
                case "btn_panel_9slice":
                case "cont_panel_soft_9slice": return new Vector4(34, 34, 34, 34);
                case "cont_pill_9slice":
                case "cont_pill_soft_9slice": return new Vector4(31, 31, 31, 31);
                case "fx_streak": return new Vector4(8, 0, 8, 0);
                default: return current;
            }
        }

        static Sprite Sp(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[Bằng Á] Thiếu hình " + path);
            return s;
        }

        /* =====================================================================
         * 3. Font TextMeshPro (Baloo 2 ExtraBold, có chữ tiếng Việt)
         * ===================================================================*/
        static void BuildFont()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (_font == null)
            {
                var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
                _font = TMP_FontAsset.CreateFontAsset(ttf);
                _font.name = "Baloo2-ExtraBold SDF";
                AssetDatabase.CreateAsset(_font, FontAssetPath);
                foreach (var tex in _font.atlasTextures) { tex.name = _font.name + " Atlas"; AssetDatabase.AddObjectToAsset(tex, _font); }
                _font.material.name = _font.name + " Material";
                AssetDatabase.AddObjectToAsset(_font.material, _font);
                // nạp sẵn chữ hay dùng để lần đầu chơi khỏi khựng
                _font.TryAddCharacters("ABCDEGHIKLMNOPQRSTUVXYabcdeghiklmnopqrstuvxyÁáÀàẢảÃãẠạĂăÂâĐđÊêÔôƠơƯưéèẻẽẹếềểễệíìỉĩịóòỏõọốồổỗộớờởỡợúùủũụứừửữựýỳỷỹỵ0123456789!?.,:·…()+-−%/ ");
                EditorUtility.SetDirty(_font);
            }
            _outline = AssetDatabase.LoadAssetAtPath<Material>(FontOutlinePath);
            if (_outline == null)
            {
                _outline = new Material(_font.material) { name = "Baloo2-ExtraBold SDF Outline" };
                AssetDatabase.CreateAsset(_outline, FontOutlinePath);
            }
            _outline.EnableKeyword("OUTLINE_ON");
            _outline.SetFloat("_OutlineWidth", .25f);
            _outline.SetColor("_OutlineColor", Ink);
            _outline.SetFloat("_FaceDilate", .1f);
            EditorUtility.SetDirty(_outline);

            // bóng nhẹ: underlay đen alpha 0.25, lệch Y −1
            _shadow = MaterialPreset(FontShadowPath, "Baloo2-ExtraBold SDF Shadow");
            _shadow.EnableKeyword("UNDERLAY_ON");
            _shadow.SetColor("_UnderlayColor", new Color(0, 0, 0, .25f));
            _shadow.SetFloat("_UnderlayOffsetY", -1f);
            _shadow.SetFloat("_UnderlaySoftness", .2f);
            EditorUtility.SetDirty(_shadow);

            // viền trắng dày cho +1 / −1
            _outlineWhite = MaterialPreset(FontWhiteOutlinePath, "Baloo2-ExtraBold SDF Outline White");
            _outlineWhite.EnableKeyword("OUTLINE_ON");
            _outlineWhite.SetFloat("_OutlineWidth", .3f);
            _outlineWhite.SetColor("_OutlineColor", Color.white);
            _outlineWhite.SetFloat("_FaceDilate", .15f);
            EditorUtility.SetDirty(_outlineWhite);

            // chữ tạo mới trong game (ô nhập tên…) cũng dùng font này
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                var p = so.FindProperty("m_defaultFontAsset");
                if (p != null) { p.objectReferenceValue = _font; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }

        /* =====================================================================
         * 4. Sprite Atlas V2: mỗi thư mục Arts/Atlas/<Tên> là một atlas
         * ===================================================================*/
        static void BuildAtlases()
        {
            Atlas(Bundles + "/Gameplay/Arts/atlas_gameplay.spriteatlasv2", GameplayArt);
            Atlas(Bundles + "/Gameplay/Arts/atlas_board.spriteatlasv2", BoardArt);
            Atlas(Bundles + "/Gameplay/Arts/atlas_characters.spriteatlasv2", CharArt, 4, 4096);
            Atlas(Bundles + "/UI/OnlineUI/Arts/atlas_online.spriteatlasv2", OnlineArt);
            Atlas(Bundles + "/UI/Common/Arts/atlas_common.spriteatlasv2", CommonArt);
            Atlas(Bundles + "/UI/PlayUI/Arts/atlas_play_ui.spriteatlasv2", PlayArt);
            Atlas(Bundles + "/UI/ResultUI/Arts/atlas_result_ui.spriteatlasv2", ResultArt);
        }

        static Material MaterialPreset(string path, string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(_font.material) { name = name };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Atlas(string path, string folder, int padding = 2, int maxSize = 2048)
        {
            try
            {
                if (!File.Exists(path))
                {
                    var asset = new SpriteAtlasAsset();
                    asset.Add(new[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder.TrimEnd('/')) });
                    SpriteAtlasAsset.Save(asset, path);
                    AssetDatabase.ImportAsset(path);
                }
                // SpriteAtlasImporter (Unity 2022+): padding 2, không xoay, không tight packing (giống Solitaire)
                var imp = AssetImporter.GetAtPath(path);
                if (imp != null)
                {
                    var t = imp.GetType();
                    t.GetProperty("packingSettings")?.SetValue(imp, new SpriteAtlasPackingSettings { blockOffset = 1, padding = padding, enableRotation = false, enableTightPacking = false, enableAlphaDilation = true });
                    t.GetProperty("textureSettings")?.SetValue(imp, new SpriteAtlasTextureSettings { filterMode = FilterMode.Bilinear, generateMipMaps = false, readable = false, sRGB = true, anisoLevel = 1 });
                    t.GetProperty("includeInBuild")?.SetValue(imp, true);
                    var plat = t.GetMethod("GetPlatformSettings")?.Invoke(imp, new object[] { "DefaultTexturePlatform" }) as TextureImporterPlatformSettings;
                    if (plat != null) { plat.maxTextureSize = maxSize; t.GetMethod("SetPlatformSettings")?.Invoke(imp, new object[] { plat }); }
                    imp.SaveAndReimport();
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Bằng Á] Không tạo được atlas {path}: {e.Message}. Game vẫn chạy với hình rời."); }
        }

        /* 5. Prefab: xem BangABuilder.Prefabs.cs (bộ giao diện v2) */


        class Configs { public UIAssetsSO UI; public AudioConfigSO Audio; public GameplayConfigSO Gameplay; }

        static Configs BuildConfigs(Prefabs p)
        {
            var c = new Configs
            {
                UI = LoadOrCreate<UIAssetsSO>(Bundles + "/Config/UI/UIAssets.asset"),
                Audio = LoadOrCreate<AudioConfigSO>(Bundles + "/Config/Audio/AudioConfig.asset"),
                Gameplay = LoadOrCreate<GameplayConfigSO>(Bundles + "/Config/Gameplay/GameplayConfig.asset"),
            };
            c.UI.Set(EAssetUI.PlayUI, p.PlayUI.GetComponent<BaseUI>());
            c.UI.Set(EAssetUI.PauseUI, p.PauseUI.GetComponent<BaseUI>());
            c.UI.Set(EAssetUI.ResultUI, p.ResultUI.GetComponent<BaseUI>());
            c.UI.Set(EAssetUI.OnlineUI, p.OnlineUI.GetComponent<BaseUI>());
            EditorUtility.SetDirty(c.UI);

            AudioClip A(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".wav");
            c.Audio.Bang = new[] { "sfx_bang_01", "sfx_bang_02", "sfx_bang_03", "sfx_bang_04", "sfx_bang_pop_01", "sfx_bang_pop_02", "sfx_bang_water_01", "sfx_bang_pang_01" }.Select(A).Where(x => x != null).ToArray();
            c.Audio.Aa = Enumerable.Range(1, 10).Select(i => A($"sfx_aa_{i:00}")).Where(x => x != null).ToArray();
            c.Audio.Music = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicDir + "bgm_main_loop.wav");
            c.Audio.Fail = A("sfx_fail"); c.Audio.Ding = A("sfx_ding"); c.Audio.Win = A("sfx_win"); c.Audio.Tick = A("sfx_tick");
            EditorUtility.SetDirty(c.Audio);
            c.Gameplay.Characters = Characters.Select(t => new CharacterData
            {
                Id = t.id, Name = t.name, Shirt = Hex(t.shirt), Hand = Hex(t.hand),
                Normal = Sp(CharArt + $"char_{t.id}_idle.png"), Yell = Sp(CharArt + $"char_{t.id}_aa.png"),
                Gun = Sp(CharArt + $"char_{t.id}_shooter.png"),
                AimBody = Sp(CharArt + $"char_{t.id}_aim_body.png"), AimGun = Sp(CharArt + $"char_{t.id}_aim_gun.png"), AimHand = Sp(CharArt + $"char_{t.id}_aim_hand.png"),
                AimPivot = new Vector2(AimPivots[t.id].x, AimPivots[t.id].y), AimAngle = AimPivots[t.id].angle,
                Avatar = Sp(CharArt + $"char_{t.id}_avatar.png"),
                Win = Sp(CharWinTex + $"char_{t.id}_win.png"),
            }).ToList();
            EditorUtility.SetDirty(c.Gameplay);
            return c;
        }

        /// <summary>Cổ tay và độ ngước sẵn của súng, chép từ Tools/CharGen/cut_gun_arm.swift.</summary>
        static readonly Dictionary<string, (float x, float y, float angle)> AimPivots = new Dictionary<string, (float, float, float)>
        {
            { "bear", (305, 328, 13f) }, { "boy", (335, 368, 9.5f) }, { "bunny", (312, 368, 13f) }, { "cat", (315, 352, 15.5f) }, { "dog", (328, 378, 10.7f) }, { "duck", (302, 335, 15f) }, { "fox", (348, 358, 17f) }, { "frog", (288, 332, 14f) }, { "koala", (285, 378, 12f) }, { "monkey", (318, 340, 15f) }, { "mouse", (308, 348, 14f) }, { "panda", (322, 338, 14f) }, { "penguin", (302, 340, 15f) }, { "pig", (320, 338, 13f) }, { "tiger", (300, 365, 10.5f) },
        };

        /// <summary>Bộ 15 nhân vật (giống Tools/CharGen/characters.json): id, tên, màu áo, màu tay.</summary>
        static readonly (string id, string name, string shirt, string hand)[] Characters =
        {
            ("boy", "Bi", "#4F9DFF", "#FFE1C6"),
            ("bunny", "Thỏ", "#FF9FC0", "#FFF6F8"),
            ("fox", "Cáo", "#F5893A", "#FFB27A"),
            ("duck", "Vịt", "#FFC928", "#FFE873"),
            ("cat", "Mèo", "#FFD36B", "#DCD5EE"),
            ("bear", "Gấu", "#8A5A3A", "#D9A77C"),
            ("panda", "Gấu Trúc", "#5BC9A0", "#3A3A48"),
            ("pig", "Heo", "#FF8FA6", "#FFC4D0"),
            ("frog", "Ếch", "#5CBF4A", "#9BE08F"),
            ("dog", "Cún", "#E8913A", "#F2D3A8"),
            ("mouse", "Chuột", "#9D95B8", "#CBD0DC"),
            ("penguin", "Cánh Cụt", "#4A8FF0", "#4A5677"),
            ("monkey", "Khỉ", "#9C6340", "#B07A55"),
            ("tiger", "Hổ", "#FF8A1F", "#FFB347"),
            ("koala", "Koala", "#8FA3C8", "#C9D3E6"),
        };

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        /* =====================================================================
         * 7. Scene Gameplay
         * ===================================================================*/
        static void BuildScene(Prefabs p, Configs c)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Bằng Á] Đã dựng prefab nhưng chưa tạo scene vì scene đang mở chưa được lưu. Chạy lại menu Bằng Á.");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Mở scene mới (Single) làm Unity dọn các asset không còn ai giữ trong bộ nhớ, nên tham chiếu cũ tới
            // ScriptableObject/prefab có thể thành null. Nạp lại theo đường dẫn trước khi gán.
            c = new Configs
            {
                UI = AssetDatabase.LoadAssetAtPath<UIAssetsSO>(Bundles + "/Config/UI/UIAssets.asset"),
                Audio = AssetDatabase.LoadAssetAtPath<AudioConfigSO>(Bundles + "/Config/Audio/AudioConfig.asset"),
                Gameplay = AssetDatabase.LoadAssetAtPath<GameplayConfigSO>(Bundles + "/Config/Gameplay/GameplayConfig.asset"),
            };
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabs + "BoardView.prefab");

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
            cam.transform.position = new Vector3(0, 0, -10);

#if ENABLE_INPUT_SYSTEM
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // module tự dùng bộ phím mặc định khi chưa gán; gán sẵn nếu được, lỗi thì bỏ qua
            try { es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions(); }
            catch (Exception e) { Debug.Log("[Bằng Á] Bỏ qua AssignDefaultActions: " + e.Message); }
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            var crt = (RectTransform)canvasGo.transform;

            var board = (GameObject)PrefabUtility.InstantiatePrefab(boardPrefab, crt);
            board.name = "Board";
            var uiRoot = Node("UIRoot", crt); Stretch(uiRoot);

            var sfxGo = new GameObject("Sfx", typeof(SfxService));
            var sfxSource = sfxGo.AddComponent<AudioSource>(); sfxSource.playOnAwake = false;
            var musicSource = sfxGo.AddComponent<AudioSource>(); musicSource.playOnAwake = false; musicSource.loop = true;
            var sfx = sfxGo.GetComponent<SfxService>();
            Wire(sfx, ("_config", c.Audio), ("_source", sfxSource), ("_music", musicSource));

            var gameplay = new GameObject("Gameplay", typeof(GameplayController)).GetComponent<GameplayController>();
            Wire(gameplay, ("_board", board.GetComponent<BoardView>()));

            var entry = new GameObject("GameEntry", typeof(GameEntry)).GetComponent<GameEntry>();
            Wire(entry, ("_uiAssets", c.UI), ("_audioConfig", c.Audio), ("_gameplayConfig", c.Gameplay),
                ("_uiRoot", uiRoot), ("_sfx", sfx), ("_gameplay", gameplay));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (c.UI == null || c.Audio == null || c.Gameplay == null)
                Debug.LogError("[Bằng Á] Scene đã tạo nhưng thiếu cấu hình trong Bundles/Config. Chạy lại menu Bằng Á > Dựng lại toàn bộ.");
        }

        /* =====================================================================
         * Tiện ích dựng UI
         * ===================================================================*/
        static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            if (parent != null) rt.SetParent(parent, false);
            return rt;
        }

        static Image Img(Transform parent, string name, string sprite, Color color, Image.Type type = Image.Type.Simple, float ppuMul = 1f)
        {
            var rt = Node(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            if (sprite != null) im.sprite = Sp(sprite);
            im.color = color; im.type = type; im.raycastTarget = false;
            im.pixelsPerUnitMultiplier = ppuMul;
            return im;
        }

        static TMP_Text Txt(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, bool outline = false)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = _font;
            if (outline && _outline != null) t.fontSharedMaterial = _outline;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        static void Size(RectTransform rt, float w, float h) => rt.sizeDelta = new Vector2(w, h);

        static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(r, t);
        }

        static void Anchors(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1); rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Center(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        }

        static void Pref(GameObject go, float h)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
        }

        static void Fixed(GameObject go, float w, float h)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = w; le.preferredHeight = le.minHeight = h;
        }

        /// <summary>Gán các trường [SerializeField] private theo tên (giống kéo thả trong Inspector).</summary>
        static void Wire(Object target, params (string field, object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in refs)
            {
                var prop = so.FindProperty(field);
                if (prop == null) { Debug.LogError($"[Bằng Á] {target.GetType().Name} không có trường {field}"); continue; }
                switch (value)
                {
                    case bool b: prop.boolValue = b; break;
                    case float f: prop.floatValue = f; break;
                    case Component comp: prop.objectReferenceValue = comp; break;
                    case Object o: prop.objectReferenceValue = o; break;
                    case null: prop.objectReferenceValue = null; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    }
}
