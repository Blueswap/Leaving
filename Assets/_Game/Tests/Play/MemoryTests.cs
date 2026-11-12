using System.Collections;
using Leaving.Dialogue;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>A memory tints the screen and shows its picture while it plays, and clears both when it ends.</summary>
    public class MemoryTests
    {
        [UnityTest]
        public IEnumerator Memory_ShowsItsPicture_ThenClears()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Chapter1.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var bridge = Object.FindAnyObjectByType<DialogueBridge>();
            var runner = Object.FindAnyObjectByType<DialogueRunner>();
            var commands = Object.FindAnyObjectByType<SetPieceCommands>();
            Image picture = GameObject.Find("Memory Canvas").transform.Find("Print/Picture").GetComponent<Image>();
            var tint = GameObject.Find("Memory Canvas").GetComponent<CanvasGroup>();

            bridge.StartNode("Mem_Photo");
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!commands.MemoryShowing && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(1f);

            Assert.IsTrue(commands.MemoryShowing, "The memory did not start.");
            Assert.IsTrue(picture.transform.parent.gameObject.activeInHierarchy, "The print is hidden.");
            Assert.IsNotNull(picture.sprite, "The print has no picture.");
            Assert.AreEqual("Photo", picture.sprite.name);
            Assert.Greater(tint.alpha, 0.9f, "The memory tint did not come up.");

            deadline = Time.realtimeSinceStartup + 20f;
            while (runner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
            {
                runner.RequestNextLine();
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsFalse(commands.MemoryShowing, "The memory did not end.");
            Assert.Less(tint.alpha, 0.05f, "The memory tint did not clear.");
        }
    }
}
