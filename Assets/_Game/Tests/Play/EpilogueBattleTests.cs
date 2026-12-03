using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.MapTracing;
using Leaving.Minigames.MoonBattle;
using Leaving.Player;
using Leaving.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>The epilogue's moon battle with Pip on the snowy hill, driven through its Yarn in the built scene.</summary>
    public class EpilogueBattleTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Epilogue.unity";

        DialogueBridge bridge;
        DialogueRunner runner;
        MinigameController controller;
        MoonBattleMinigame battle;
        readonly List<string> nodes = new List<string>();
        // Every line of text that was on screen, so a test can check what was said.
        readonly HashSet<string> seen = new HashSet<string>();

        // The die: mine and theirs alternate, my roll first.
        int mine = 6, theirs = 1;
        bool theirTurn;

        [UnitySetUp]
        public IEnumerator Load()
        {
            nodes.Clear();
            seen.Clear();
            mine = 6;
            theirs = 1;
            theirTurn = false;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bridge = UnityEngine.Object.FindAnyObjectByType<DialogueBridge>();
            runner = PlayTestUtility.MainRunner();
            controller = UnityEngine.Object.FindAnyObjectByType<MinigameController>();
            battle = controller.Find("battle_pip") as MoonBattleMinigame;
            Time.timeScale = 8f;
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            Time.timeScale = 1f;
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
        public IEnumerator Epilogue_HasHillWithPip_AndNoMapTracing()
        {
            Assert.IsInstanceOf<MoonBattleMinigame>(battle, "The epilogue has the battle under the name battle_pip.");
            var config = (MoonBattleConfig)controller.ConfigFor(battle);
            Assert.AreEqual("Epi_Battle", config.talkPrefix);
            Assert.AreEqual("Pip", config.opponent);
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<MapTracingMinigame>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);

            var manager = UnityEngine.Object.FindAnyObjectByType<AreaManager>();
            Area hill = manager.Areas.FirstOrDefault(a => a.name == "Hill");
            Area kitchen = manager.Areas.FirstOrDefault(a => a.name == "Kitchen");
            Assert.IsNotNull(hill, "The epilogue has a hill next to the kitchen.");
            Assert.IsNotNull(kitchen);

            AreaExit[] exits = UnityEngine.Object.FindObjectsByType<AreaExit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsTrue(exits.Any(e => e.transform.IsChildOf(kitchen.transform) && e.name == "ExitToHill"), "A way up the hill from the kitchen.");
            Assert.IsTrue(exits.Any(e => e.transform.IsChildOf(hill.transform) && e.name == "ExitToKitchen"), "A way back down.");

            Interactable pip = hill.GetComponentsInChildren<Interactable>(true).FirstOrDefault(i => i.YarnNode == "Epi_Pip");
            Assert.IsNotNull(pip, "Pip stands on the hill with the node Epi_Pip.");

            Transform maple = hill.transform.Find("Environment/MapleTree");
            Assert.IsNotNull(maple);
            Assert.IsFalse(maple.Cast<Transform>().Any(t => t.name.StartsWith("Canopy") || t.name.StartsWith("FallenLeaves")), "The maple is bare.");
            yield break;
        }

        [UnityTest]
        public IEnumerator BendingOnce_LeadsToClose()
        {
            battle.UseDie(Die);
            runner.onNodeStart.AddListener(nodes.Add);
            bridge.StartNode("Epi_Pip");
            bool bent = false;
            yield return AdvanceUntil(() => nodes.Contains("Epi_Lights"), 120f, "The battle never reached the closing lights.", () =>
            {
                if (bent)
                    return "Lunar";
                bent = true;
                return "Make up a rule";
            });
            Assert.IsTrue(nodes.Contains("Epi_Close"), "Bending a rule leads to the close ending.");
            Assert.IsFalse(nodes.Contains("Epi_Far"));
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$epi_played_along", out bool along) && along);
        }

        [UnityTest]
        public IEnumerator WinningStraight_LeadsToFar()
        {
            battle.UseDie(Die);
            runner.onNodeStart.AddListener(nodes.Add);
            bridge.StartNode("Epi_Pip");
            yield return AdvanceUntil(() => nodes.Contains("Epi_Lights"), 120f, "The battle never reached the closing lights.", () => null);
            Assert.IsTrue(nodes.Contains("Epi_Far"), "Winning without bending leads to the far ending.");
            Assert.IsFalse(nodes.Contains("Epi_Close"));
            Assert.IsTrue(controller.LastWon);
            Assert.IsTrue(seen.Any(t => t.Contains("You win")), "The test is reading the dialogue text.");
            Assert.IsFalse(seen.Any(t => t.Contains("I won fair")), "The narrator won; the ending must not have Pip claim the win.");
        }

        [UnityTest]
        public IEnumerator LosingStraight_AlsoReachesTheEnding_ChosenByPlayedAlong()
        {
            mine = 1;
            theirs = 6;
            battle.UseDie(Die);
            runner.onNodeStart.AddListener(nodes.Add);
            bridge.StartNode("Epi_Pip");
            yield return AdvanceUntil(() => nodes.Contains("Epi_Lights"), 120f, "A lost battle never reached the closing lights.", () => null);
            Assert.IsFalse(controller.LastWon);
            Assert.AreEqual(1, nodes.Count(n => n == "Epi_Battle_Start"), "There is no loss loop.");
            Assert.IsTrue(nodes.Contains("Epi_Far"));
        }

        // ------------------------------------------------------------------ driving the conversation

        bool InCommand() =>
            battle.StepRunning
            || (battle.State == MinigameState.Active && !battle.Ready);

        static OptionItem FindAnyOption() =>
            UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None).FirstOrDefault(o => o.isActiveAndEnabled && o.interactable);

        /// <param name="pickMove">Which option's text to pick at a battle turn (prefix), or null for the phase's suited move.</param>
        IEnumerator AdvanceUntil(Func<bool> condition, float seconds, string failure, Func<string> pickMove)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            float pickAt = 0f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                foreach (TMPro.TMP_Text shown in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
                    if (shown.isActiveAndEnabled && !string.IsNullOrEmpty(shown.text))
                        seen.Add(shown.text);
                OptionItem[] options = UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                    .Where(o => o.isActiveAndEnabled && o.interactable).ToArray();
                if (options.Length > 0)
                {
                    if (pickAt == 0f)
                        pickAt = Time.realtimeSinceStartup + 0.6f;
                    if (Time.realtimeSinceStartup >= pickAt)
                    {
                        pickAt = 0f;
                        bool isTurn = options.Any(o => o.Option.Line.TextWithoutCharacterName.Text.StartsWith("Lunar Spear"));
                        OptionItem choice = null;
                        if (isTurn)
                        {
                            string want = pickMove();
                            if (want == null)
                            {
                                runner.VariableStorage.TryGetValue("$moon_phase", out string phase);
                                want = phase == "new" ? "Shadow Step" : phase == "half" ? "Pumpkin Shield" : "Lunar Spear";
                            }
                            choice = options.FirstOrDefault(o => o.Option.Line.TextWithoutCharacterName.Text.StartsWith(want));
                        }
                        else
                        {
                            // Anything that is not a refusal: "Not yet" would send Pip away.
                            choice = options.FirstOrDefault(o => !o.Option.Line.TextWithoutCharacterName.Text.StartsWith("Not yet"));
                        }
                        (choice ?? options[0]).InvokeOptionSelected();
                    }
                }
                else if (runner.IsDialogueRunning && !InCommand())
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.IsTrue(condition(), failure);
        }
    }
}
