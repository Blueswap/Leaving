using System.Collections;
using Leaving.Core;
using Leaving.Player;
using Leaving.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>The fader and the chapter transition, built in memory. Sleeping loads the real Chapter 2 scene.</summary>
    public class ChapterTransitionTests
    {
        const string InputPath = "Assets/_Game/Input/LeavingInput.inputactions";

        GameObject root;
        ScreenFader fader;
        ChapterTransition transition;
        PlayerMovement player;
        Interactor interactor;
        int loads;

        void CountLoad(Scene scene, LoadSceneMode mode) => loads++;

        IEnumerator Build(string cardText)
        {
            root = new GameObject("TransitionTest");
            root.SetActive(false);
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(root.transform);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(20f, 1f, 4f);

            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(root.transform);
            player = playerObject.AddComponent<PlayerMovement>();
            SetField(player, "actions", input);
            interactor = playerObject.AddComponent<Interactor>();
            SetField(interactor, "actions", input);
            SetField(interactor, "prompt", MakePrompt(root.transform));

            var faderObject = new GameObject("Fader", typeof(RectTransform), typeof(CanvasGroup));
            faderObject.transform.SetParent(root.transform);
            var cardObject = new GameObject("Card", typeof(RectTransform));
            cardObject.transform.SetParent(faderObject.transform, false);
            TMP_Text card = cardObject.AddComponent<TextMeshProUGUI>();
            fader = faderObject.AddComponent<ScreenFader>();
            SetField(fader, "startBlack", true);
            SetField(fader, "card", card);

            transition = root.AddComponent<ChapterTransition>();
            SetField(transition, "nextScene", "Chapter2");
            SetField(transition, "cardText", cardText);
            SetField(transition, "player", player);
            SetField(transition, "interactor", interactor);
            SetField(transition, "fader", fader);
            SetField(transition, "actions", input);

            loads = 0;
            SceneManager.sceneLoaded += CountLoad;
            root.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void Destroy()
        {
            SceneManager.sceneLoaded -= CountLoad;
            if (root != null)
                Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Opening_StartsBlackAndFadesIn()
        {
            yield return Build(string.Empty);
            Assert.Greater(fader.Alpha, 0.5f, "The chapter opens from black.");
            yield return WaitUntil(() => fader.Alpha == 0f, 3f, "The opening fade did not finish.");
            Assert.IsFalse(fader.CardVisible);
        }

        [UnityTest]
        public IEnumerator NewerFade_WinsOverOlder()
        {
            yield return Build(string.Empty);
            // The opening fade-in is running. A travel fade-out starts on top of it.
            yield return fader.FadeOut();
            Assert.AreEqual(1f, fader.Alpha, "The fade-out finished black.");
            // Outlive the opening fade: it must not clear the screen when its time runs out.
            yield return new WaitForSecondsRealtime(ChapterTransition.SleepFade + 0.2f);
            Assert.AreEqual(1f, fader.Alpha, "The older fade-in cleared the screen.");
        }

        [UnityTest]
        public IEnumerator Sleep_LocksThePlayerAndLoadsTheNextScene()
        {
            yield return Build(string.Empty);
            transition.Sleep();
            Assert.IsTrue(transition.IsSleeping);
            Assert.IsFalse(player.MovementEnabled);
            Assert.IsFalse(interactor.enabled);

            yield return WaitUntil(() => loads > 0, 6f, "Chapter2 did not load.");
            Assert.AreEqual(1, loads);
        }

        [UnityTest]
        public IEnumerator Sleep_CalledTwice_LoadsOnce()
        {
            yield return Build(string.Empty);
            transition.Sleep();
            yield return new WaitForSecondsRealtime(0.3f);
            transition.Sleep();

            yield return WaitUntil(() => loads > 0, 6f, "Chapter2 did not load.");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1, loads);
        }

        [UnityTest]
        public IEnumerator Sleep_WithACard_ShowsItBeforeLoading()
        {
            yield return Build("To be continued");
            transition.Sleep();

            yield return WaitUntil(() => fader.CardVisible, 3f, "The card did not show.");
            Assert.AreEqual(1f, fader.Alpha, "The card shows on black.");
            Assert.AreEqual(0, loads, "The next scene waits for the card.");

            yield return WaitUntil(() => loads > 0, 6f, "Chapter2 did not load after the card.");
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(condition(), failure);
        }
    }
}
