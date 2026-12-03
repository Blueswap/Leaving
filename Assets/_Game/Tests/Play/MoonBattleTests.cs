using System;
using System.Collections;
using System.Collections.Generic;
using Leaving.Minigames;
using Leaving.Minigames.MoonBattle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>The moon battle as a stepped minigame: one round per step, with a die the test controls.</summary>
    public class MoonBattleTests
    {
        GameObject root;
        MoonBattleMinigame game;
        MoonBattleView view;
        MoonBattleConfig config;

        [UnitySetUp]
        public IEnumerator Build()
        {
            root = new GameObject("BattleTest");
            root.SetActive(false);
            view = new GameObject("View").AddComponent<MoonBattleView>();
            view.transform.SetParent(root.transform);
            game = new GameObject("Game").AddComponent<MoonBattleMinigame>();
            game.transform.SetParent(root.transform);
            SetField(game, "view", view);
            config = MoonBattleConfig.CreateChapter3();
            root.SetActive(true);
            Time.timeScale = 8f;
            yield return null;
        }

        [TearDown]
        public void Destroy()
        {
            Time.timeScale = 1f;
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.DestroyImmediate(config);
        }

        /// <summary>The rolls in order, then round again.</summary>
        static Func<int> Die(params int[] rolls)
        {
            int i = 0;
            return () => rolls[i++ % rolls.Length];
        }

        IEnumerator Begin(Func<int> die)
        {
            game.UseDie(die);
            game.ApplyConfig(config);
            game.Begin();
            yield return Until(() => game.Ready, "The battle never became ready.");
        }

        IEnumerator Step(string move)
        {
            Assert.IsTrue(game.PlayStep(1, move), "The step was not accepted.");
            yield return Until(() => !game.StepRunning, "The step never finished.");
        }

        static IEnumerator Until(Func<bool> condition, string failure)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(condition(), failure);
        }

        static Dictionary<string, object> Vars(MinigameBase game)
        {
            var all = new Dictionary<string, object>();
            foreach ((string name, object value) in game.StepVariables())
                all[name] = value;
            return all;
        }

        [Test]
        public void Battle_IsStepped_AndTheyStandStill()
        {
            Assert.IsTrue(game.Stepped);
            Assert.IsFalse(game.PlayerCanMove);
        }

        [UnityTest]
        public IEnumerator Step_PlaysOneRound_SetsVariables()
        {
            // Every roll a 6: my first hit is the one Someone cancels, and his Bat Swarm (suits the new moon) crits.
            yield return Begin(Die(6));
            yield return Step("shadow_step");

            Dictionary<string, object> vars = Vars(game);
            Assert.AreEqual("crescent", vars["$moon_phase"], "The phase for the next round.");
            Assert.AreEqual(6, vars["$my_roll"]);
            Assert.AreEqual(6, vars["$their_roll"]);
            Assert.AreEqual("Bat Swarm", vars["$their_move"]);
            Assert.AreEqual(1, vars["$hearts_me"]);
            Assert.AreEqual(3, vars["$hearts_them"]);
            Assert.AreEqual(true, vars["$cancelled"]);
            Assert.AreEqual(false, vars["$played_along"]);
            Assert.AreEqual(StepResult.Fail, game.LastStepResult, "A cancelled hit did no damage.");
            Assert.AreEqual(0, game.LastStepScore);
        }

        [UnityTest]
        public IEnumerator Step_ReportsDamageAsTheResult()
        {
            config.opponentBends = 0;
            yield return Begin(Die(6));
            yield return Step("shadow_step");
            Assert.AreEqual(StepResult.Great, game.LastStepResult, "A crit does 2.");
            Assert.AreEqual(2, game.LastStepScore);
            Assert.AreEqual(1, Vars(game)["$hearts_them"]);

            yield return Step("lunar_spear");   // crescent: no bonus, 6 is a plain hit
            Assert.AreEqual(StepResult.Ok, game.LastStepResult);
            Assert.AreEqual(1, game.LastStepScore);
        }

        [UnityTest]
        public IEnumerator HeartsZero_FinishesWon()
        {
            config.opponentBends = 0;
            yield return Begin(Die(6));
            yield return Step("shadow_step");
            Assert.AreEqual(MinigameState.Active, game.State);
            yield return Step("lunar_spear");
            Assert.AreEqual(MinigameState.Won, game.State);
            Assert.AreEqual(0, Vars(game)["$hearts_them"]);
        }

        [UnityTest]
        public IEnumerator HeartsZero_FinishesLost()
        {
            // I roll 1 every time; he rolls 6.
            yield return Begin(Die(1, 6));
            yield return Step("lunar_spear");
            yield return Step("lunar_spear");
            Assert.AreEqual(MinigameState.Lost, game.State);
            Assert.AreEqual(0, Vars(game)["$hearts_me"]);
        }

        [UnityTest]
        public IEnumerator Begin_AfterALoss_StartsAFreshBattle_WithoutTeardown()
        {
            yield return Begin(Die(1, 6));
            yield return Step("lunar_spear");
            yield return Step("lunar_spear");
            Assert.AreEqual(MinigameState.Lost, game.State);

            game.Begin();
            Assert.IsFalse(game.Ready, "Setup runs again.");
            yield return Until(() => game.Ready, "The battle never became ready again.");
            Assert.AreEqual(3, Vars(game)["$hearts_me"]);
            Assert.AreEqual(3, Vars(game)["$hearts_them"]);
            Assert.AreEqual("new", Vars(game)["$moon_phase"]);
            Assert.AreEqual(3, view.MyHearts);
        }

        [UnityTest]
        public IEnumerator Talk_RolledThenOutcome_Raised()
        {
            var heard = new List<string>();
            game.OnTalk += heard.Add;

            config.opponentBends = 0;
            yield return Begin(Die(6));
            yield return Step("shadow_step");
            Assert.AreEqual(new[] { "rolled", "hit_me" }, heard, "He crit me.");

            heard.Clear();
            yield return Step("lunar_spear");   // the winning hit: he has no turn, so nothing about him
            Assert.AreEqual(new[] { "rolled" }, heard);
        }

        [UnityTest]
        public IEnumerator Talk_Cancelled_And_Missed()
        {
            var heard = new List<string>();
            game.OnTalk += heard.Add;

            yield return Begin(Die(6, 1));       // I roll 6; he rolls 1 and misses
            yield return Step("shadow_step");   // the first hit is cancelled
            Assert.AreEqual(new[] { "rolled", "cancelled" }, heard);

            heard.Clear();
            yield return Step("lunar_spear");
            Assert.AreEqual(new[] { "rolled", "missed_me" }, heard);
        }

        [UnityTest]
        public IEnumerator View_ShowsPhaseOfNextRound()
        {
            yield return Begin(Die(1));
            Assert.AreEqual(MoonPhase.New, view.Phase);
            Assert.AreEqual(3, view.MyHearts);
            Assert.AreEqual(3, view.TheirHearts);

            yield return Step("lunar_spear");
            Assert.AreEqual(MoonPhase.Crescent, view.Phase);
            yield return Step("lunar_spear");
            Assert.AreEqual(MoonPhase.Half, view.Phase);
            Assert.AreEqual(3, view.TheirHearts);
        }

        [UnityTest]
        public IEnumerator View_FadesInBeforeReady_AndOutOnTeardown()
        {
            game.UseDie(Die(1));
            game.ApplyConfig(config);
            game.Begin();
            Assert.IsFalse(game.Ready);
            yield return Until(() => game.Ready, "Never ready.");
            Assert.IsTrue(view.Visible);

            yield return game.Teardown();
            Assert.IsFalse(view.Visible);
        }

        [UnityTest]
        public IEnumerator View_ShowsTheHeartsAndTheDie()
        {
            config.opponentBends = 0;
            yield return Begin(Die(6, 1));
            yield return Step("shadow_step");
            Assert.AreEqual(1, view.TheirHearts, "A crit takes two.");
            Assert.AreEqual(3, view.MyHearts, "He rolled 1 and missed.");
            Assert.AreEqual(1, view.Die);
        }

        [UnityTest]
        public IEnumerator Seed_MakesTheRollsRepeatable()
        {
            config.seed = 7;
            game.ApplyConfig(config);
            game.Begin();
            yield return Until(() => game.Ready, "Never ready.");
            yield return Step("shadow_step");
            object first = Vars(game)["$my_roll"];
            object theirs = Vars(game)["$their_roll"];

            game.Begin();   // still active: no restart
            Assert.AreEqual(MinigameState.Active, game.State);
            var second = new GameObject("Second").AddComponent<MoonBattleMinigame>();
            second.transform.SetParent(root.transform);
            second.ApplyConfig(config);
            second.Begin();
            yield return Until(() => second.Ready, "Never ready.");
            second.PlayStep(1, "shadow_step");
            yield return Until(() => !second.StepRunning, "The step never finished.");
            Assert.AreEqual(first, Vars(second)["$my_roll"]);
            Assert.AreEqual(theirs, Vars(second)["$their_roll"]);
        }

        [UnityTest]
        public IEnumerator MakingItUp_SetsPlayedAlong()
        {
            MoonBattleConfig epilogue = MoonBattleConfig.CreateEpilogue();
            try
            {
                game.UseDie(Die(1));
                game.ApplyConfig(epilogue);
                game.Begin();
                yield return Until(() => game.Ready, "Never ready.");
                yield return Step("make_it_up");
                Assert.AreEqual(true, Vars(game)["$played_along"]);
                Assert.AreEqual(StepResult.Ok, game.LastStepResult, "It always lands for 1.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(epilogue);
            }
        }
    }
}
