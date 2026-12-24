// Chơi thử Bom chuyền tay với bot ngay trong scene demo, không cần server.
// Chạy trong Unity: Window > General > Test Runner > PlayMode > Run All.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Features.BombPass;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Foundation.UI.Common;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    public class BombPassTests
    {
        const string ScenePath = "Assets/Game/Bundles/Scenes/BombPass_Demo.unity";

        [TearDown] public void Restore() { Time.captureFramerate = 0; Controls.ForceTouch = null; }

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
            Press(v.GetComponentInChildren<PressArea>());
        }

        static void Press(PressArea hit)
        {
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

        /// <summary>Đợi tới lúc bạn cầm bom và cả hai người kế bên còn chơi, không ai bị chặn, bom chưa nổ ngay.</summary>
        static IEnumerator MyTurn(BombPassDemo demo)
        {
            for (int f = 0; f < 6000; f++)
            {
                if (demo.Finished || demo.Game == null || !demo.Game.State.Alive[demo.Me]) { demo.Seed++; demo.Restart(); for (int k = 0; k < 600 && demo.Referee == null; k++) yield return null; yield return null; }
                var s = demo.Referee.State;
                if (demo.Game != null && s.Phase == BombPhase.Holding && s.Holder == demo.Me && demo.Game.State.Phase == BombPhase.Holding && demo.Game.State.Holder == demo.Me && BombRules.Targets(s).Count == 2 && demo.Game.UI.Bomb.SecondsShown > 1) yield break;
                yield return null;
            }
            Assert.Fail("chờ mãi không tới lượt mình");
        }

        static (int left, int right) Beside(BombPassDemo demo)
        {
            var n = BombRules.Neighbors(demo.Referee.State, demo.Me).OrderBy(i => demo.Game.UI.Players[i].Rect.position.x).ToList();
            float gap = Mathf.Abs(demo.Game.UI.Players[n[0]].Rect.position.x - demo.Game.UI.Players[n[1]].Rect.position.x);
            return gap > 1 ? (n[0], n[1]) : demo.Game.UI.Sides(demo.Me, n);   // ngồi mép bàn: hai người nằm trên dưới nhau
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator KeysPassLeftAndRight()
        {
            var old = (InputSystem.settings.editorInputBehaviorInPlayMode, InputSystem.settings.backgroundBehavior);
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;   // chạy được cả khi Unity không ở trước mặt
            var kb = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(kb);
            try
            {
                Controls.ForceTouch = false;
                yield return Open(5, false);
                var demo = Object.FindAnyObjectByType<BombPassDemo>();
                foreach (var (key, left) in new[] { (Key.A, true), (Key.D, false), (Key.LeftArrow, true), (Key.RightArrow, false), (Key.Comma, true), (Key.Period, false) })
                {
                    yield return MyTurn(demo);
                    var side = Beside(demo);
                    int me = demo.Me, to = -1;
                    demo.Referee.Thrown += (a, b, ms) => { if (a == me && to < 0) to = b; };
                    kb.MakeCurrent();
                    InputSystem.QueueStateEvent(kb, new KeyboardState(key));
                    yield return null; yield return null;
                    InputSystem.QueueStateEvent(kb, new KeyboardState());
                    Assert.AreEqual(left ? side.left : side.right, to, $"phím {key}");
                    yield return null;
                }
                Assert.IsFalse(Object.FindObjectsByType<ThrowButtonView>(FindObjectsSortMode.None).Any(), "máy tính mà vẫn hiện nút chuyền");
            }
            finally { (InputSystem.settings.editorInputBehaviorInPlayMode, InputSystem.settings.backgroundBehavior) = old; InputSystem.RemoveDevice(kb); }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PhoneButtonsPassLeftAndRight()
        {
            Controls.ForceTouch = true;
            yield return Open(5, false);
            var demo = Object.FindAnyObjectByType<BombPassDemo>();
            foreach (bool left in new[] { true, false })
            {
                yield return MyTurn(demo);
                var side = Beside(demo);
                int me = demo.Me, to = -1;
                demo.Referee.Thrown += (a, b, ms) => { if (a == me && to < 0) to = b; };
                var buttons = Object.FindObjectsByType<ThrowButtonView>(FindObjectsSortMode.None).Where(b => b.name != "ShieldButton").OrderBy(b => b.transform.position.x).ToList();
                Assert.AreEqual(2, buttons.Count);
                Assert.IsTrue(buttons.All(b => b.Ready));
                Press(buttons[left ? 0 : 1].GetComponent<PressArea>());
                Assert.AreEqual(left ? side.left : side.right, to);
                Assert.IsFalse(buttons.Any(b => b.Ready), "ném rồi mà nút vẫn sáng");
            }
        }

        /// <summary>Đợi tới lúc một người vừa ném bom về phía bạn được <paramref name="ms"/>.</summary>
        static IEnumerator Incoming(BombPassDemo demo, float ms)
        {
            for (int f = 0; f < 8000; f++)
            {
                if (demo.Finished || demo.Game == null || !demo.Game.State.Alive[demo.Me]) { demo.Seed++; demo.Restart(); for (int k = 0; k < 600 && demo.Referee == null; k++) yield return null; yield return null; }
                var s = demo.Referee.State;
                if (s.Phase == BombPhase.Flying && s.Holder == demo.Me && !s.Stun[demo.Me] && demo.Game.State.Phase == BombPhase.Flying)
                {
                    for (float t = 0; t < ms; t += 1000 * Time.deltaTime) yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("chờ mãi không ai ném cho mình");
        }

        static IEnumerator ShieldWorks(BombPassDemo demo, System.Func<IEnumerator> open)
        {
            // đúng lúc: bom dội về người ném
            yield return Incoming(demo, 200);
            int me = demo.Me, thrower = demo.Referee.State.From, back = -1, stuns = 0;
            demo.Referee.Thrown += (a, b, ms) => { if (a == me && demo.Referee.Bounced && back < 0) back = b; };
            demo.Referee.Stunned += (seat, ms) => { if (seat == me) stuns++; };
            yield return open();
            Assert.IsTrue(demo.Game.UI.Players[me].Shielded, "không thấy khiên");
            for (int f = 0; f < 12 && back < 0; f++) yield return null;
            Assert.AreEqual(thrower, back, "bom không dội về người ném");
            yield return null;
            Assert.AreEqual(0, stuns);
            Assert.AreEqual(back, demo.Game.State.Holder);
            Assert.IsFalse(demo.Game.UI.Players[me].Shielded);

            // bấm bừa lúc bom ở tay người khác: hụt, choáng
            for (int f = 0; f < 200 && !(demo.Referee.State.Phase == BombPhase.Holding && demo.Game.State.Phase == BombPhase.Holding && demo.Referee.State.Holder != me); f++) yield return null;
            var state = demo.Referee.State;
            state.Cfg.HoldMs = 100000;
            yield return open();
            for (int f = 0; f < 12 && stuns == 0 && state.Holder != me && state.Phase != BombPhase.Boom; f++) yield return null;
            if (stuns == 0) yield break;   // bom vừa kịp bay tới khiên hoặc nổ mất
            yield return null;
            Assert.IsTrue(demo.Game.UI.Players[me].Stunned, "không thấy choáng");
            yield return open();
            Assert.IsFalse(state.Shield[me], "đang choáng mà mở được khiên");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SpaceOpensTheShield()
        {
            var old = (InputSystem.settings.editorInputBehaviorInPlayMode, InputSystem.settings.backgroundBehavior);
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(kb);
            try
            {
                Controls.ForceTouch = false;
                yield return Open(5, false);
                IEnumerator Space()
                {
                    kb.MakeCurrent();
                    InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space));
                    yield return null; yield return null;
                    InputSystem.QueueStateEvent(kb, new KeyboardState());
                }
                yield return ShieldWorks(Object.FindAnyObjectByType<BombPassDemo>(), Space);
            }
            finally { (InputSystem.settings.editorInputBehaviorInPlayMode, InputSystem.settings.backgroundBehavior) = old; InputSystem.RemoveDevice(kb); }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PhoneShieldButtonOpensTheShield()
        {
            Controls.ForceTouch = true;
            yield return Open(5, false);
            IEnumerator Tap() { Press(Object.FindObjectsByType<ThrowButtonView>(FindObjectsSortMode.None).Single(b => b.name == "ShieldButton").GetComponent<PressArea>()); yield return null; }
            yield return ShieldWorks(Object.FindAnyObjectByType<BombPassDemo>(), Tap);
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
