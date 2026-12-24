// Màn chính, hộp nhập mã, báo lỗi và mất kết nối. Không cần server: cố tình trỏ vào địa chỉ không có ai nghe.
// Chạy trong Unity: Window > General > Test Runner > PlayMode > Run All.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using Game.App;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Data;
using Game.Features.Online.UI;
using Game.Foundation.UI.Common;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    public class ScreensTests
    {
        const string Nobody = "ws://[::1]:5998";   // không phải localhost nên game không tự bật server

        GameplayController _game;
        static T Open<T>() where T : Component => Object.FindAnyObjectByType<T>(FindObjectsInactive.Exclude);
        static object Field(object o, string n) => o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
        static string TextOf(object label) => (string)label.GetType().GetProperty("text").GetValue(label);

        static void Click(object button)
        {
            var hit = ((Component)button).GetComponentInChildren<PressArea>().gameObject;
            var e = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(hit, e, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(hit, e, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(hit, e, ExecuteEvents.pointerClickHandler);
        }

        static IEnumerator Until(Func<bool> done, string what)
        {
            for (float t = Time.realtimeSinceStartup; !done() && Time.realtimeSinceStartup - t < 10;) yield return null;
            Assert.IsTrue(done(), "chờ mãi: " + what);
        }

        IEnumerator Home()
        {
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Bundles/Scenes/Gameplay.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            _game = Open<GameEntry>().Gameplay;
            var settings = (GameSettings)Field(_game, "_settings");
            settings.DoNotSave = true; settings.ServerAddress = Nobody;
            yield return Until(() => Open<OnlineUI>() != null, "màn chính");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RoomCodeFillsTheSlotsAndErrorsStayInTheBox()
        {
            yield return Home();
            var ui = Open<OnlineUI>();
            Click(Field(ui, "_joinOpenButton"));
            Assert.IsTrue(ui.JoinOpen);
            var input = Field(ui, "_codeInput"); var text = input.GetType().GetProperty("text");
            var error = (Component)Field(ui, "_joinStatus");

            text.SetValue(input, "a7k");
            yield return null;
            var letters = (Array)Field(ui, "_codeLetters");
            Assert.AreEqual("A,7,K,", string.Join(",", TextOf(letters.GetValue(0)), TextOf(letters.GetValue(1)), TextOf(letters.GetValue(2)), TextOf(letters.GetValue(3))));

            Click(Field(ui, "_joinButton"));
            Assert.IsTrue(error.gameObject.activeSelf);
            StringAssert.Contains("4 ký tự", TextOf(error));

            text.SetValue(input, "a7k2");
            Assert.IsFalse(error.gameObject.activeSelf, "gõ tiếp mà lỗi cũ còn đó");
            Click(Field(ui, "_joinButton"));
            yield return Until(() => TextOf(error).Contains("Không kết nối được"), "báo lỗi trong hộp nhập mã");
            Assert.IsNull(Open<MessageUI>(), "hiện hai hộp lỗi cùng lúc");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator CreatingWithoutAServerShowsANotice()
        {
            yield return Home();
            Click(Field(Open<OnlineUI>(), "_createButton"));
            yield return Until(() => Open<MessageUI>() != null, "hộp thông báo");
            StringAssert.Contains("Không kết nối được", Open<MessageUI>().Text);
            Click(Field(Open<MessageUI>(), "_ok"));
            yield return Until(() => Open<MessageUI>() == null, "đóng thông báo");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LostConnectionCanRetryOrGoHome()
        {
            yield return Home();
            typeof(GameplayController).GetMethod("ShowLost", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_game, new object[] { "A7K2" });
            var lost = Open<MessageUI>();
            Click(Field(lost, "_ok"));
            yield return Until(() => lost.Text.Contains("Không kết nối được"), "báo thử lại không được");
            Assert.IsFalse((bool)Field(lost, "_busy"), "không bấm thử lại lần nữa được");

            Click(Field(lost, "_ok"));       // đang thử lại thì bỏ, về màn chính
            Click(Field(lost, "_cancel"));
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsNull(Open<MessageUI>(), "đã về màn chính mà còn báo lỗi của lần nối đã bỏ");
            Assert.IsFalse((bool)Field(Open<OnlineUI>(), "_busy"));
        }
    }
}
#endif
