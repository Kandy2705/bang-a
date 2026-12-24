// Mỗi trò trong danh sách phải mở được, và đóng lại thì không để sót gì.
#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Game.Features.Gameplay;
using Game.Features.MiniGames;
using Game.Features.Gameplay.Core;
using Game.Foundation.UI;
using Game.Foundation.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests.PlayMode
{
    public class MiniGameTests
    {
        const string Config = "Assets/Game/Bundles/Config/";
        class Host : MonoBehaviour { }

        [Test]
        public void EveryServerGameIsInTheCatalogOnce()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MiniGameCatalogSO>(Config + "MiniGames/MiniGameCatalog.asset");
            CollectionAssert.AreEquivalent(PartyGames.All.Select(g => g.Id), catalog.Games.Select(g => g.Id));
            foreach (var g in catalog.Games)
            {
                foreach (var text in new[] { g.Title, g.Help }) Assert.IsFalse(string.IsNullOrEmpty(text), g.name + " thiếu chữ");
                Assert.IsNotNull(g.LoadIcon(), g.name + " thiếu hình");
                var rule = PartyGames.Find(g.Id);
                Assert.AreEqual((rule.Min, rule.Max), (g.MinPlayers, g.MaxPlayers), g.name + ": số người khác với luật");
            }
        }

        [Test]
        public void EveryScreenCanBeLoaded()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UIAssetsSO>(Config + "UI/UIAssets.asset");
            foreach (EAssetUI id in System.Enum.GetValues(typeof(EAssetUI)))
                Assert.IsNotNull(assets.Find(id)?.Load(), "thiếu màn " + id);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ScreensOpenAndLeaveNothingBehind()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MiniGameCatalogSO>(Config + "MiniGames/MiniGameCatalog.asset");
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfigSO>(Config + "Gameplay/GameplayConfig.asset");
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var sfx = new GameObject("Sfx").AddComponent<SfxService>();
            var loader = new MiniGameLoader(canvas.AddComponent<Host>(), (RectTransform)canvas.transform);
            foreach (var info in catalog.Games)
            {
                var ctx = new MiniGameContext { Info = info, Sfx = sfx, Players = Enumerable.Range(0, 4).Select(i => new MiniGamePlayer { Name = "P" + i, Look = config.Character(i) }).ToList(), Send = _ => { } };
                MiniGame game = null;
                loader.Open(ctx, g => game = g);
                Assert.IsTrue(loader.Loading);
                for (int f = 0; f < 600 && loader.Loading; f++) yield return null;
                Assert.IsNotNull(game, info.Title + " không mở được");
                Assert.IsTrue(ctx.Players.All(p => p.Look.Poses != null), "thiếu hình nhân vật");
                Assert.IsNull(config.Character(5).Poses, "nạp cả nhân vật không ngồi trong ván");
                game.Begin(ctx);
                yield return null;
                Assert.IsTrue(game.Playing);
                if (info.Id == PartyGames.BangA)
                    foreach (bool phone in new[] { false, true })
                    {
                        Controls.ForceTouch = phone;
                        yield return null; yield return null;
                        Assert.AreEqual(phone, game.GetComponentsInChildren<RectTransform>().Any(r => r.name == "AaButton"), "nút Á chỉ có trên điện thoại");
                    }
                Controls.ForceTouch = null;

                loader.Close();
                yield return null;
                Assert.IsTrue(game == null, "đóng rồi mà màn chơi vẫn còn");
                Assert.IsTrue(ctx.Players.All(p => p.Look.Poses == null && p.Look.Guns == null), "vẫn giữ hình nhân vật");

                // đóng ngay lúc đang nạp: không được hiện ra nữa
                bool shown = false;
                loader.Open(ctx, _ => shown = true);
                loader.Close();
                for (int f = 0; f < 60; f++) yield return null;
                Assert.IsFalse(shown || loader.Current != null, "đã huỷ mà màn chơi vẫn hiện");
            }
            Object.Destroy(canvas); Object.Destroy(sfx.gameObject);
        }
    }
}
#endif
