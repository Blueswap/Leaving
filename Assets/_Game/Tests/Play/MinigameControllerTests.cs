using System.Collections;
using System.Text.RegularExpressions;
using Leaving.Core;
using Leaving.Minigames;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    public class FakeConfig : MinigameConfig
    {
    }

    public class FakeMinigame : MinigameBase<FakeConfig>
    {
        public FakeConfig Applied => Config;
        public void End(bool won) => Finish(won);
        public void SayEvent(string eventName) => Talk(eventName);
        protected override void OnBegin() { }
    }

    /// <summary>A controller with a default minigame and one named entry.</summary>
    public class MinigameControllerTests
    {
        GameObject root;
        MinigameController controller;
        ChapterState chapter;
        FakeMinigame first, second;
        FakeConfig firstConfig, secondConfig;

        [UnitySetUp]
        public IEnumerator Build()
        {
            root = new GameObject("ControllerTest");
            root.SetActive(false);
            chapter = root.AddComponent<ChapterState>();
            first = new GameObject("First").AddComponent<FakeMinigame>();
            first.transform.SetParent(root.transform);
            second = new GameObject("Second").AddComponent<FakeMinigame>();
            second.transform.SetParent(root.transform);
            firstConfig = ScriptableObject.CreateInstance<FakeConfig>();
            secondConfig = ScriptableObject.CreateInstance<FakeConfig>();

            controller = root.AddComponent<MinigameController>();
            SetField(controller, "minigame", first);
            SetField(controller, "config", firstConfig);
            SetField(controller, "chapter", chapter);
            var serialized = new SerializedObject(controller);
            SerializedProperty named = serialized.FindProperty("named");
            Assert.IsNotNull(named, "MinigameController has no 'named' list.");
            named.arraySize = 1;
            SerializedProperty entry = named.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("id").stringValue = "second";
            entry.FindPropertyRelative("minigame").objectReferenceValue = second;
            entry.FindPropertyRelative("config").objectReferenceValue = secondConfig;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(firstConfig);
            Object.Destroy(secondConfig);
        }

        [Test]
        public void Begin_WithNoName_RunsTheDefault()
        {
            controller.Begin();
            Assert.AreEqual(MinigameState.Active, first.State);
            Assert.AreSame(firstConfig, first.Applied);
            Assert.AreEqual(MinigameState.Idle, second.State);
            Assert.AreSame(first, controller.Minigame);
        }

        [Test]
        public void Begin_WithAName_RunsThatEntry()
        {
            controller.Begin("second");
            Assert.AreEqual(MinigameState.Active, second.State);
            Assert.AreSame(secondConfig, second.Applied);
            Assert.AreEqual(MinigameState.Idle, first.State);
            Assert.AreSame(second, controller.Minigame);
            Assert.AreSame(secondConfig, controller.Config);
            Assert.IsTrue(controller.IsRunning);
        }

        [Test]
        public void Begin_WithAnUnknownName_RunsNothing()
        {
            LogAssert.Expect(LogType.Error, new Regex("nope"));
            controller.Begin("nope");
            Assert.AreEqual(MinigameState.Idle, first.State);
            Assert.AreEqual(MinigameState.Idle, second.State);
            Assert.IsFalse(controller.IsRunning);
        }

        [Test]
        public void Win_OnANamedEntry_SetsLastWonAndTheChapterFlag()
        {
            controller.Begin("second");
            second.End(true);
            Assert.IsTrue(controller.LastWon);
            Assert.IsTrue(chapter.MinigameComplete);
            Assert.IsFalse(controller.IsRunning);
        }

        [Test]
        public void Loss_OnANamedEntry_LeavesTheChapterFlag()
        {
            controller.Begin("second");
            second.End(false);
            Assert.IsFalse(controller.LastWon);
            Assert.IsFalse(chapter.MinigameComplete);
        }
    }
}
