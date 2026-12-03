using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.LeafCatching;
using Leaving.Minigames.MapTracing;
using Leaving.Minigames.MoonBattle;
using Leaving.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>The Halloween battle inside the built Chapter 3, driven through its Yarn.</summary>
    public class MoonBattleChapterTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter3.unity";

        DialogueBridge bridge;
        DialogueRunner runner;
        MinigameController controller;
        MoonBattleMinigame battle;
        ChapterState chapter;
        readonly List<string> nodes = new List<string>();

        // The die: mine and theirs alternate, my roll first.
        int mine = 1, theirs = 6;
        bool theirTurn;

        [UnitySetUp]
        public IEnumerator Load()
        {
            nodes.Clear();
            mine = 1;
            theirs = 6;
            theirTurn = false;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bridge = UnityEngine.Object.FindAnyObjectByType<DialogueBridge>();
            runner = PlayTestUtility.MainRunner();
            controller = UnityEngine.Object.FindAnyObjectByType<MinigameController>();
            chapter = UnityEngine.Object.FindAnyObjectByType<ChapterState>();
            battle = controller.Find("battle") as MoonBattleMinigame;

            var manager = UnityEngine.Object.FindAnyObjectByType<AreaManager>();
            Area park = manager.Areas.First(area => area.name == "Park");
            manager.Travel(park, park.MinX + 9f);
            yield return WaitUntil(() => !manager.IsTravelling, 3f, "Did not reach the park.");
            Time.timeScale = 8f;
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            Time.timeScale = 1f;
            // Stopping a conversation that waits on a choice makes Yarn complain, so answer it first.
            OptionItem pending = FindAnyOption();
            if (pending != null)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                // "Not yet." ends the conversation; "Six, then." would start leaf-catching under the stop.
                OptionItem notYet = UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                    .FirstOrDefault(o => o.isActiveAndEnabled && o.interactable && o.Option.Line.TextWithoutCharacterName.Text.StartsWith("Not yet"));
                OptionItem choice = notYet != null ? notYet : pending;
                if (choice != null)
                    choice.InvokeOptionSelected();
                yield return new WaitForSecondsRealtime(0.6f);
            }
            if (runner != null && runner.IsDialogueRunning)
            {
                runner.Stop().Forget();
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        int Die()
        {
            theirTurn = !theirTurn;
            return theirTurn ? mine : theirs;
        }

        [UnityTest]
        public IEnumerator Ch3_Scene_HasBattle_NotMapTracing()
        {
            Assert.IsInstanceOf<MoonBattleMinigame>(controller.Find("battle"));
            Assert.IsNull(controller.Find("map_tracing"), "Chapter 3 no longer traces the map.");
            Assert.IsInstanceOf<LeafCatchingMinigame>(controller.Find(null), "Leaf-catching stays the default.");
            Assert.IsInstanceOf<MoonBattleConfig>(controller.ConfigFor(battle));
            Assert.AreEqual("Ch3_Battle", controller.ConfigFor(battle).talkPrefix);
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<MapTracingMinigame>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            yield break;
        }

        [UnityTest]
        public IEnumerator Ch3_Battle_LossLoopsBack_UntilWin()
        {
            // First I lose: I roll 1, he rolls 6. When the loss has been spoken, the die turns: I roll 6, he rolls 1.
            battle.UseDie(Die);
            runner.onNodeStart.AddListener(name =>
            {
                nodes.Add(name);
                if (name == "Ch3_Battle_Lost")
                {
                    mine = 6;
                    theirs = 1;
                    theirTurn = false;
                }
            });

            bridge.StartNode("Ch3_Moon_Argue");
            yield return AdvanceUntil(() => nodes.Contains("Ch3_LeafCatching_Ask") && FindAnyOption() != null, 90f,
                "The battle never reached the leaf-catching question.");

            Assert.AreEqual(1, nodes.Count(n => n == "Ch3_Battle_Lost"), "Lost once, then won.");
            Assert.AreEqual(1, nodes.Count(n => n == "Ch3_Battle_Won"));
            Assert.Less(nodes.IndexOf("Ch3_Battle_Lost"), nodes.IndexOf("Ch3_Battle_Won"));
            Assert.AreEqual(2, nodes.Count(n => n == "Ch3_Battle_Start"), "The loss loops back to the start.");
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch3_battle_done", out bool done) && done);
            Assert.IsTrue(controller.LastWon);
        }

        [UnityTest]
        public IEnumerator Ch3_Battle_ThePlayerCannotMove_AndTheOverlayGoesAway()
        {
            battle.UseDie(Die);
            mine = 6;
            theirs = 1;
            runner.onNodeStart.AddListener(nodes.Add);
            bridge.StartNode("Ch3_Moon_Argue");
            yield return AdvanceUntil(() => nodes.Contains("Ch3_Battle_Turn") && battle.Ready, 60f, "The battle never started.");
            Assert.IsTrue(battle.View.Visible, "The overlay is up during the battle.");
            Assert.IsFalse(UnityEngine.Object.FindAnyObjectByType<Leaving.Player.PlayerMovement>().MovementEnabled);

            yield return AdvanceUntil(() => nodes.Contains("Ch3_LeafCatching_Ask") && FindAnyOption() != null, 90f, "The win never came.");
            Assert.IsFalse(battle.View.Visible, "end_minigame puts the overlay away.");
        }

        // ------------------------------------------------------------------ driving the conversation

        bool InCommand() =>
            battle.StepRunning
            || (battle.State == MinigameState.Active && !battle.Ready);

        static OptionItem FindAnyOption() =>
            UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None).FirstOrDefault(o => o.isActiveAndEnabled && o.interactable);

        string Phase()
        {
            runner.VariableStorage.TryGetValue("$moon_phase", out string phase);
            return phase;
        }

        static string MoveFor(string phase) => phase == "new" ? "Shadow Step" : phase == "half" ? "Pumpkin Shield" : "Lunar Spear";

        IEnumerator AdvanceUntil(Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            float pickAt = 0f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                OptionItem[] options = UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                    .Where(o => o.isActiveAndEnabled && o.interactable).ToArray();
                if (options.Length > 0 && !condition())
                {
                    // Options need a moment to appear before they take a click.
                    if (pickAt == 0f)
                        pickAt = Time.realtimeSinceStartup + 0.6f;
                    if (Time.realtimeSinceStartup >= pickAt)
                    {
                        string want = MoveFor(Phase());
                        OptionItem choice = options.FirstOrDefault(o => o.Option.Line.TextWithoutCharacterName.Text.StartsWith(want)) ?? options[0];
                        pickAt = 0f;
                        choice.InvokeOptionSelected();
                    }
                }
                else if (runner.IsDialogueRunning && !InCommand())
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.IsTrue(condition(), failure);
        }

        static IEnumerator WaitUntil(Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(condition(), failure);
        }
    }
}
