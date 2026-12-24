// Chơi thử Bom chuyền tay với bot ngay trong scene demo, không cần server.
// Chạy trong Unity: Window > General > Test Runner > PlayMode > Run All.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Features.BombPass;
using Game.Features.Gameplay.Core;
using Game.Foundation.UI.Common;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    public class BombPassTests
    {
        const string ScenePath = "Assets/Game/Bundles/Scenes/BombPass_Demo.unity";

        [TearDown] public void Restore() { Time.captureFramerate = 0; }

        static IEnumerator Open(int players, bool watch)
        {
            Time.captureFramerate = 20;   // chạy theo số khung hình, máy nhanh chậm đều ra như nhau
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            var demo = Object.FindAnyObjectByType<BombPassDemo>();
            demo.Players = players; demo.Watch = watch; demo.Seed = 7;
            demo.Restart();
            for (int f = 0; f < 600 && demo.Referee == null; f++) yield return null;   // đợi nạp màn chơi
            Assert.IsNotNull(demo.Game, "không nạp được màn chơi");
            yield return null;
        }

        /// <summary>Bấm đúng chỗ người này trên màn hình, đi qua hệ thống chạm thật (bị thứ khác che thì test hỏng).</summary>
        static void Tap(BombPlayerView v)
        {
            var hit = v.GetComponentInChildren<PressArea>();
            var rt = (RectTransform)hit.transform;
            var e = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center)) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            Assert.IsNotEmpty(hits, "bấm không trúng gì");
            Assert.AreSame(hit.gameObject, hits[0].gameObject, "chỗ bấm bị che");
            ExecuteEvents.Execute(hits[0].gameObject, e, ExecuteEvents.pointerDownHandler);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TappingAPlayerThrowsTheBomb()
        {
            yield return Open(5, false);
            var demo = Object.FindAnyObjectByType<BombPassDemo>();
            var s = demo.Referee.State;
            var thrown = new List<(int from, int to)>();
            demo.Referee.Thrown += (a, b, ms) => thrown.Add((a, b));

            // chưa tới tay mình thì bấm không có tác dụng gì
            int me = demo.Me, other = (me + 1) % 5;
            if (s.Holder != me) { Tap(demo.Game.UI.Players[other]); Assert.IsFalse(thrown.Any(t => t.from == me)); }

            for (int f = 0; f < 4000 && !(demo.Game.State.Holder == me && demo.Game.State.Phase == BombPhase.Holding && s.Phase == BombPhase.Holding); f++) yield return null;
            Assert.AreEqual(me, s.Holder, "bom không tới tay mình");
            int far = Enumerable.Range(0, 5).First(i => i != me && s.Alive[i] && !BombRules.Neighbors(s, me).Contains(i));   // trước đó có thể đã có người bị loại
            Assert.AreEqual(Mathf.CeilToInt(demo.Referee.FuseLeftMs / 1000f), demo.Game.UI.Bomb.SecondsShown, 1, "đồng hồ trên bom lệch với trọng tài");
            Tap(demo.Game.UI.Players[far]);
            Assert.IsFalse(thrown.Any(t => t.from == me), "ném được cho người không ngồi cạnh");
            int to = BombRules.Targets(s)[0];
            Tap(demo.Game.UI.Players[to]);
            Assert.AreEqual((me, to), thrown.Last());
            yield return null;
            Assert.IsFalse(demo.Game.UI.Players.Any(p => p.Pickable), "ném rồi vẫn chọn được người");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PlaysToOneSurvivor()
        {
            yield return Open(4, true);
            var demo = Object.FindAnyObjectByType<BombPassDemo>();
            for (int f = 0; f < 6000 && !demo.Finished; f++) yield return null;
            Assert.IsTrue(demo.Finished, "ván không kết thúc");
            CollectionAssert.AreEqual(demo.Referee.State.Alive, demo.Game.State.Alive, "màn hình lệch với trọng tài");
            Assert.AreEqual(1, demo.Game.State.AliveCount);
            Assert.AreEqual(3, demo.Game.UI.Players.Count(p => p.Out));
            for (int f = 0; f < 2000 && demo.Game != null; f++) yield return null;
            Assert.IsNull(demo.Game, "hết ván mà màn chơi vẫn còn");
        }
    }
}
#endif
