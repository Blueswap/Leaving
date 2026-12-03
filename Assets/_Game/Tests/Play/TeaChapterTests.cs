using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.TeaSteeping;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>The tea scene in the built Chapter 4 and Chapter 5, read through by Yarn with the cups played by the test.</summary>
    public class TeaChapterTests
    {
        DialogueBridge bridge;
        DialogueRunner runner;
        TeaSteepingMinigame minigame;
        MinigameController controller;
        ChapterState chapter;
        TMP_Text asideText;
        readonly List<string> asideLines = new List<string>();

        IEnumerator Load(string scene)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bridge = Object.FindAnyObjectByType<DialogueBridge>();
            runner = PlayTestUtility.MainRunner();
            minigame = Object.FindAnyObjectByType<TeaSteepingMinigame>();
            controller = Object.FindAnyObjectByType<MinigameController>();
            chapter = Object.FindAnyObjectByType<ChapterState>();
            AsidePresenter presenter = Object.FindAnyObjectByType<AsidePresenter>(FindObjectsInactive.Include);
            asideText = (TMP_Text)typeof(AsidePresenter).GetField("text", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(presenter);
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            OptionItem pending = FindAnyOption();
            if (pending != null)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                if (pending != null)
                    pending.InvokeOptionSelected();
                yield return new WaitForSecondsRealtime(0.2f);
            }
            if (runner != null && runner.IsDialogueRunning)
            {
                runner.Stop().Forget();
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        static OptionItem FindAnyOption() =>
            Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None).FirstOrDefault(o => o.isActiveAndEnabled && o.interactable);

        static OptionItem FindOption(string text) =>
            Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                .FirstOrDefault(o => o.isActiveAndEnabled && o.interactable && o.Option.Line.TextWithoutCharacterName.Text.StartsWith(text));

        /// <summary>Records each new line the aside strip shows.</summary>
        void WatchAsides()
        {
            string shown = asideText != null && asideText.gameObject.activeInHierarchy ? asideText.text : "";
            if (shown.Length > 0 && (asideLines.Count == 0 || asideLines[asideLines.Count - 1] != shown))
                asideLines.Add(shown);
        }

        // Plays a step by hand: pours to full, lets go, lets the tea steep, lifts the leaves.
        void BrewCurrent(float steep)
        {
            foreach (TeaCup _ in minigame.Cups.ToList())
            {
                minigame.PourFor(2f);
                minigame.ReleasePour();
            }
            minigame.SteepFor(steep);
            for (int i = 0; i < minigame.Cups.Count && minigame.StepRunning; i++)
            {
                minigame.Select(i);
                minigame.LiftLeaves();
            }
        }

        [UnityTest]
        public IEnumerator Ch4_Cup2Retry_ChoiceOnce_RevealOnce()
        {
            yield return Load("Chapter4");
            int choiceSets = 0, cup2Attempts = 0;
            bool choiceShowing = false;
            int lastLevel = 0;
            bridge.StartNode("Ch4_Tea");

            float deadline = Time.realtimeSinceStartup + 120f;
            bool stepHandled = false;
            while (Time.realtimeSinceStartup < deadline && (runner.IsDialogueRunning || controller.IsRunning))
            {
                WatchAsides();
                OptionItem told = FindOption("I don't know when I'll be back");
                if (told != null && !choiceShowing)
                    choiceSets++;
                choiceShowing = told != null;

                if (minigame.StepRunning && !stepHandled)
                {
                    stepHandled = true;
                    int level = minigame.Level;
                    if (level == 2)
                        cup2Attempts++;
                    lastLevel = level;
                    // Let a moment pass so the talk has begun, then play the cup: cup 2 is spoiled the first time.
                    yield return new WaitForSecondsRealtime(0.4f);
                    BrewCurrent(level == 2 && cup2Attempts == 1 ? 1f : 4f);
                    continue;
                }
                if (!minigame.StepRunning)
                    stepHandled = false;

                OptionItem option = FindAnyOption();
                if (option != null)
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    // Retry the failed cup; take either answer to the reveal.
                    OptionItem pick = FindOption("Again") ?? FindOption("I don't know when I'll be back") ?? FindAnyOption();
                    if (pick != null)
                        pick.InvokeOptionSelected();
                    yield return null;
                    continue;
                }
                if (runner.IsDialogueRunning && !minigame.StepRunning)
                    runner.RequestNextLine();
                yield return null;
            }

            Assert.IsFalse(runner.IsDialogueRunning, "The conversation never finished.");
            Assert.AreEqual(2, cup2Attempts, "Cup 2 was retried once.");
            Assert.AreEqual(3, lastLevel);
            Assert.AreEqual(1, choiceSets, "The choice is asked once, not again on the retry.");
            Assert.AreEqual(1, asideLines.Count(l => l.Contains("I've got a job.")), "The reveal is not replayed on the retry.");
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch4_told", out bool told2) && told2);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch4_tea_done", out bool done) && done);
            Assert.IsTrue(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator Ch5_OneCup_Alone_AndASpillRetries()
        {
            yield return Load("Chapter5");
            bridge.StartNode("Ch5_Tea");
            int attempts = 0;
            bool handled = false;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < deadline && (runner.IsDialogueRunning || controller.IsRunning))
            {
                if (minigame.StepRunning && !handled)
                {
                    handled = true;
                    attempts++;
                    yield return null;
                    if (attempts == 1)
                        minigame.PourFor(3f);       // nobody to steady it
                    else
                        BrewCurrent(4f);
                    continue;
                }
                if (!minigame.StepRunning)
                    handled = false;
                if (FindAnyOption() == null && runner.IsDialogueRunning && !minigame.StepRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.AreEqual(2, attempts);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch5_tea_done", out bool done) && done);
            Assert.IsTrue(chapter.MinigameComplete);
        }
    }
}
