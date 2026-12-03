using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.MoonBattle
{
    /// <summary>
    /// The pretend battle, one round per Yarn step. The player stands where they are; the overlay shows the moon, the
    /// hearts and the die while Yarn offers the moves. Each step plays a round, narrates it as asides, and reports in
    /// Yarn variables.
    /// </summary>
    public class MoonBattleMinigame : MinigameBase<MoonBattleConfig>
    {
        [SerializeField] MoonBattleView view;
        [SerializeField] float afterRoll = 0.3f;

        BattleRules rules;
        System.Random random;
        int randomSeed;
        Func<int> dieOverride;
        TurnOutcome last;
        bool played;

        public override bool PlayerCanMove => false;
        public override bool Stepped => true;
        public MoonBattleView View => view;
        public BattleRules Rules => rules;

        /// <summary>Test hook: rolls come from this die instead of the config's seed. Set before Begin.</summary>
        public void UseDie(Func<int> die) => dieOverride = die;

        protected override void OnBegin()
        {
            // A retry after a loss arrives here without Teardown having run, so nothing is assumed about the last game.
            StopAllCoroutines();
            rules = new BattleRules(Config, dieOverride ?? NextDie());
            played = false;
            last = default;
            if (view != null)
                view.Reset(Config.hearts, rules.Phase);
            StartCoroutine(Setup());
        }

        // One generator for the whole minigame, so a seeded battle that is lost does not repeat itself on the retry.
        Func<int> NextDie()
        {
            if (random == null || randomSeed != Config.seed)
            {
                randomSeed = Config.seed;
                random = Config.seed != 0 ? new System.Random(Config.seed) : new System.Random();
            }
            System.Random source = random;
            return () => source.Next(1, Config.dieSides + 1);
        }

        IEnumerator Setup()
        {
            // Even with the overlay already up (a retry after a loss), a step waits a frame for the new battle.
            yield return null;
            if (view != null && !view.Visible)
                yield return view.FadeIn();
            Ready = true;
        }

        protected override void OnStep(int index, string choice)
        {
            StartCoroutine(RunRound(choice));
        }

        IEnumerator RunRound(string moveId)
        {
            int myBefore = rules.MyHearts;
            TurnOutcome outcome;
            try
            {
                outcome = rules.PlayRound(moveId);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError(exception.Message, this);
                CompleteStep(StepResult.Fail, 0);
                yield break;
            }
            last = outcome;
            played = true;

            if (view != null)
            {
                view.FlashMove(moveId);
                if (outcome.myRoll > 0)
                    yield return view.RollDie(outcome.myRoll);
            }
            if (view != null)
                view.SetHearts(myBefore, rules.TheirHearts);
            Talk("rolled");

            if (outcome.theirMove != null && view != null)
            {
                yield return new WaitForSeconds(afterRoll);
                view.FlashMove(outcome.theirMove);
                yield return view.RollDie(outcome.theirRoll);
                view.SetHearts(rules.MyHearts, rules.TheirHearts);
            }
            if (view != null)
                view.SetPhase(rules.Phase);

            if (outcome.cancelled)
                Talk("cancelled");
            else if (outcome.theirMove != null)
                Talk(outcome.theirDamage > 0 ? "hit_me" : "missed_me");

            StepResult result = outcome.myDamage >= 2 ? StepResult.Great : outcome.myDamage == 1 ? StepResult.Ok : StepResult.Fail;
            CompleteStep(result, outcome.myDamage);
            if (rules.Over)
                Finish(rules.Won);
        }

        public override IEnumerable<(string name, object value)> StepVariables()
        {
            yield return ("$moon_phase", rules != null ? rules.Phase.ToString().ToLowerInvariant() : "new");
            yield return ("$my_roll", played ? last.myRoll : 0);
            yield return ("$their_roll", played ? last.theirRoll : 0);
            yield return ("$their_move", LabelOf(played ? last.theirMove : null));
            yield return ("$hearts_me", rules != null ? rules.MyHearts : 0);
            yield return ("$hearts_them", rules != null ? rules.TheirHearts : 0);
            yield return ("$cancelled", played && last.cancelled);
            yield return ("$played_along", rules != null && rules.PlayerBentRules);
        }

        string LabelOf(string moveId)
        {
            if (string.IsNullOrEmpty(moveId))
                return string.Empty;
            BattleMove move = Config.opponentMoves.Find(m => m.id == moveId);
            return move != null ? move.label : moveId;
        }

        public override IEnumerator Teardown()
        {
            Ready = false;
            if (view != null && view.Visible)
                yield return view.FadeOut();
        }
    }
}
