using System.Collections;
using System.Collections.Generic;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Yarn.Unity;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>MinigameTalk: talk events become asides named from the raising minigame's own config.</summary>
    public class MinigameTalkTests
    {
        GameObject root;
        MinigameController controller;
        FakeMinigame game, named;
        FakeConfig gameConfig, namedConfig;
        DialogueRunner asideRunner, mainRunner;
        AsideChannel channel;
        DialogueBridge bridge;
        List<string> started;

        [UnitySetUp]
        public IEnumerator Build()
        {
            YarnProject project = AsideTests.Compile();
            root = new GameObject("TalkTest");
            root.SetActive(false);
            var chapter = root.AddComponent<ChapterState>();
            game = new GameObject("Game").AddComponent<FakeMinigame>();
            game.transform.SetParent(root.transform);
            named = new GameObject("Named").AddComponent<FakeMinigame>();
            named.transform.SetParent(root.transform);
            gameConfig = ScriptableObject.CreateInstance<FakeConfig>();
            gameConfig.talkPrefix = "Fake";
            namedConfig = ScriptableObject.CreateInstance<FakeConfig>();
            namedConfig.talkPrefix = "Alt";

            controller = root.AddComponent<MinigameController>();
            SetField(controller, "minigame", game);
            SetField(controller, "config", gameConfig);
            SetField(controller, "chapter", chapter);
            var serialized = new SerializedObject(controller);
            SerializedProperty list = serialized.FindProperty("named");
            list.arraySize = 1;
            SerializedProperty entry = list.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("id").stringValue = "alt";
            entry.FindPropertyRelative("minigame").objectReferenceValue = named;
            entry.FindPropertyRelative("config").objectReferenceValue = namedConfig;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var storage = root.AddComponent<InMemoryVariableStorage>();

            var asideObject = new GameObject("Aside");
            asideObject.transform.SetParent(root.transform);
            asideObject.SetActive(false);
            asideRunner = asideObject.AddComponent<DialogueRunner>();
            var presenter = asideObject.AddComponent<AsidePresenter>();
            SetField(asideRunner, "yarnProject", project);
            SetField(asideRunner, "variableStorage", storage);
            SetField(asideRunner, "dialoguePresenters", new Object[] { presenter });
            channel = asideObject.AddComponent<AsideChannel>();
            SetField(channel, "runner", asideRunner);
            asideObject.SetActive(true);
            started = new List<string>();
            asideRunner.onNodeStart.AddListener(started.Add);

            var talkObject = new GameObject("Talk");
            talkObject.transform.SetParent(root.transform);
            talkObject.SetActive(false);
            var talk = talkObject.AddComponent<MinigameTalk>();
            SetField(talk, "controller", controller);
            SetField(talk, "channel", channel);
            talkObject.SetActive(true);

            // A bridge with its own main runner, to run <<end_minigame>>.
            var mainObject = new GameObject("Main");
            mainObject.transform.SetParent(root.transform);
            mainObject.SetActive(false);
            mainRunner = mainObject.AddComponent<DialogueRunner>();
            SetField(mainRunner, "yarnProject", project);
            SetField(mainRunner, "variableStorage", storage);
            var playerObject = new GameObject("Player");
            playerObject.SetActive(false);
            playerObject.transform.SetParent(root.transform);
            var player = playerObject.AddComponent<PlayerMovement>();
            SetField(player, "actions", AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/_Game/Input/LeavingInput.inputactions"));
            playerObject.SetActive(true);
            bridge = mainObject.AddComponent<DialogueBridge>();
            SetField(bridge, "runner", mainRunner);
            SetField(bridge, "player", player);
            SetField(bridge, "minigames", controller);
            SetField(bridge, "chapter", chapter);
            SetField(bridge, "asides", channel);
            mainObject.SetActive(true);

            root.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(gameConfig);
            Object.Destroy(namedConfig);
        }

        [Test]
        public void TalkEvent_SpeaksTheNodePrefix_Underscore_Event()
        {
            game.SayEvent("hi");
            Assert.IsTrue(channel.IsPlaying);
            CollectionAssert.AreEqual(new[] { "Fake_hi" }, started);
        }

        [Test]
        public void TalkEvent_UsesTheConfigOfTheMinigameThatSpoke_EvenWhenItIsNotCurrent()
        {
            controller.Begin(null);
            Assert.AreSame(game, controller.Minigame, "The default game is the current one.");
            named.SayEvent("hi");
            CollectionAssert.AreEqual(new[] { "Alt_hi" }, started);
        }

        [Test]
        public void TalkEvent_WithEmptyPrefix_DoesNothing()
        {
            gameConfig.talkPrefix = "";
            game.SayEvent("hi");
            Assert.IsFalse(channel.IsPlaying);
            Assert.IsEmpty(started);
        }

        [Test]
        public void TalkEvent_ForAMissingNode_IsSilent()
        {
            game.SayEvent("nothing_here");
            Assert.IsFalse(channel.IsPlaying);
        }

        // A long aside (well over the test's wait) and a queued must: only Clear() can end them in time.
        void StartLongAsideWithQueuedMust()
        {
            game.SayEvent("long");
            game.SayEvent("must");
            Assert.IsTrue(channel.IsPlaying);
            Assert.AreEqual(1, channel.QueuedCount);
            Assert.Greater(AsidePresenter.SecondsFor("Someone: This is a very long aside that would take a good while to read aloud, far longer than any test waits for it."), 3f);
        }

        IEnumerator AssertSilencedAndStaysSilent()
        {
            yield return null;
            yield return null;
            Assert.IsFalse(channel.IsPlaying, "The aside should be gone within two frames.");
            Assert.AreEqual(0, channel.QueuedCount);
            // The queued must does not play afterwards.
            float until = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsFalse(channel.IsPlaying);
            CollectionAssert.AreEqual(new[] { "Fake_long" }, started, "The queued must must not speak after the clear.");
        }

        [UnityTest]
        public IEnumerator Aside_ClearsWhenAMinigameFinishes()
        {
            controller.Begin(null);
            StartLongAsideWithQueuedMust();
            game.End(true);
            yield return AssertSilencedAndStaysSilent();
        }

        [UnityTest]
        public IEnumerator EndMinigame_ClearsAsides()
        {
            StartLongAsideWithQueuedMust();
            mainRunner.StartDialogue("Test_End").Forget();
            float deadline = Time.realtimeSinceStartup + 3f;
            while (!mainRunner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            while (mainRunner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(mainRunner.IsDialogueRunning, "<<end_minigame>> never completed.");
            yield return AssertSilencedAndStaysSilent();
        }
    }
}
