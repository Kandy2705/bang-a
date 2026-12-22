// Mở scene Gameplay và kiểm tra game vào thẳng màn hình chơi online, không lỗi.
// Chạy trong Unity: Window > General > Test Runner > PlayMode > Run All.
using System.Collections;
using Game.App;
using Game.Features.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    public class FullGameTests
    {
        const string ScenePath = "Assets/Game/Bundles/Scenes/Gameplay.unity";

        [UnityTest]
        public IEnumerator OpensOnlineScreen()
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            yield return SceneManager.LoadSceneAsync("Gameplay");
#endif
            yield return null;
            var entry = Object.FindAnyObjectByType<GameEntry>();
            Assert.IsNotNull(entry, "scene Gameplay thiếu GameEntry");
            Assert.AreEqual(GameplayController.EPhase.None, entry.Gameplay.Phase);
            Assert.IsNotNull(Object.FindAnyObjectByType<Game.Features.Online.UI.OnlineUI>(), "chưa mở màn hình online");
        }
    }
}
