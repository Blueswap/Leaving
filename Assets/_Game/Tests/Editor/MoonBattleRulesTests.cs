using System;
using Leaving.Minigames.MoonBattle;
using NUnit.Framework;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>The moon battle rules, with a scripted die.</summary>
    public class MoonBattleRulesTests
    {
        MoonBattleConfig config;

        [SetUp]
        public void Make() => config = MoonBattleConfig.CreateChapter3();

        [TearDown]
        public void Destroy() => UnityEngine.Object.DestroyImmediate(config);

        /// <summary>A die that returns these rolls in order, then starts again.</summary>
        static Func<int> Die(params int[] rolls)
        {
            int i = 0;
            return () => rolls[i++ % rolls.Length];
        }

        [Test]
        public void Phase_CyclesNewCrescentHalfFull()
        {
            config.opponentBends = 0;
            config.hearts = 10; // survive five rounds of rolling 1
            var rules = new BattleRules(config, Die(1));
            var seen = new MoonPhase[5];
            var played = new MoonPhase[5];
            for (int i = 0; i < 5; i++)
            {
                seen[i] = rules.Phase;
                played[i] = rules.PlayRound("shadow_step").phase;
            }
            var expected = new[] { MoonPhase.New, MoonPhase.Crescent, MoonPhase.Half, MoonPhase.Full, MoonPhase.New };
            Assert.AreEqual(expected, seen);
            Assert.AreEqual(expected, played, "the outcome records the phase it was played under");
            Assert.AreEqual(MoonPhase.Crescent, rules.Phase, "Phase after a call is the next round's");
            Assert.AreEqual(6, rules.Round);
        }

        [Test]
        public void SuitedMove_AddsBonus()
        {
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(2, 1));
            var outcome = rules.PlayRound("shadow_step"); // round 1 is New
            Assert.AreEqual(2, outcome.myRoll);
            Assert.AreEqual(4, outcome.myTotal);
            Assert.AreEqual(1, outcome.myDamage);
            Assert.AreEqual(2, rules.TheirHearts);
        }

        [Test]
        public void UnsuitedMove_GetsNoBonus()
        {
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(2, 1));
            var outcome = rules.PlayRound("lunar_spear");
            Assert.AreEqual(2, outcome.myTotal);
            Assert.AreEqual(0, outcome.myDamage);
        }

        [Test]
        public void Total7_Crits_ForTwo()
        {
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(5, 1));
            var outcome = rules.PlayRound("shadow_step"); // 5 + 2
            Assert.AreEqual(7, outcome.myTotal);
            Assert.AreEqual(2, outcome.myDamage);
            Assert.AreEqual(1, rules.TheirHearts);
        }

        [Test]
        public void OpponentCancelsFirstHit_Only()
        {
            var rules = new BattleRules(config, Die(6, 1, 4, 1));
            var first = rules.PlayRound("shadow_step");
            Assert.IsTrue(first.cancelled);
            Assert.AreEqual(0, first.myDamage);
            Assert.AreEqual(3, rules.TheirHearts);

            var second = rules.PlayRound("shadow_step"); // Crescent, 4 hits
            Assert.IsFalse(second.cancelled);
            Assert.AreEqual(1, second.myDamage);
            Assert.AreEqual(2, rules.TheirHearts);
        }

        [Test]
        public void OpponentDoesNotCancelAMiss()
        {
            var rules = new BattleRules(config, Die(1, 1, 6, 1));
            Assert.IsFalse(rules.PlayRound("lunar_spear").cancelled);
            Assert.IsTrue(rules.PlayRound("shadow_step").cancelled); // the bend was still unspent
        }

        [Test]
        public void BendsRules_AlwaysHitsOne_AndFlags()
        {
            config.playerMoves.Add(new BattleMove("make_it_up", "Make up a rule", MoonPhase.New, true));
            var rules = new BattleRules(config, Die(1));
            Assert.IsFalse(rules.PlayerBentRules);
            var outcome = rules.PlayRound("make_it_up");
            Assert.AreEqual(1, outcome.myDamage);
            Assert.AreEqual(0, outcome.myRoll);
            Assert.IsFalse(outcome.cancelled);
            Assert.IsTrue(rules.PlayerBentRules);
            Assert.AreEqual(2, rules.TheirHearts);
        }

        [Test]
        public void BendsRules_CannotBeCancelled_AndLeavesTheCancelForALaterHit()
        {
            config.playerMoves.Add(new BattleMove("make_it_up", "Make up a rule", MoonPhase.New, true));
            var rules = new BattleRules(config, Die(1, 6, 1)); // bend uses no roll
            Assert.AreEqual(1, rules.PlayRound("make_it_up").myDamage);
            Assert.IsTrue(rules.PlayRound("shadow_step").cancelled);
        }

        [Test]
        public void TheirHeartsZero_WonAndOver()
        {
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(6, 1, 4, 1));
            rules.PlayRound("shadow_step");   // 8, crit: 3 -> 1
            Assert.IsFalse(rules.Over);
            var last = rules.PlayRound("shadow_step"); // 4: 1 -> 0
            Assert.AreEqual(0, rules.TheirHearts);
            Assert.IsTrue(rules.Over);
            Assert.IsTrue(rules.Won);
            Assert.IsNull(last.theirMove, "the opponent doesn't move once beaten");
            Assert.AreEqual(3, rules.MyHearts);
        }

        [Test]
        public void MyHeartsZero_LostAndOver()
        {
            var rules = new BattleRules(config, Die(1, 6));
            rules.PlayRound("lunar_spear"); // opponent Bat Swarm in New: 6 + 2 crit
            Assert.AreEqual(1, rules.MyHearts);
            rules.PlayRound("lunar_spear");
            Assert.AreEqual(0, rules.MyHearts);
            Assert.IsTrue(rules.Over);
            Assert.IsFalse(rules.Won);
        }

        [Test]
        public void HeartsNeverGoBelowZero()
        {
            config.hearts = 1;
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(6, 1));
            rules.PlayRound("shadow_step"); // crit for 2 against 1 heart
            Assert.AreEqual(0, rules.TheirHearts);
        }

        [Test]
        public void OpponentPicksTheMoveThatSuitsThePhase_ElseTheFirst()
        {
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(1));
            Assert.AreEqual("bat_swarm", rules.PlayRound("lunar_spear").theirMove);      // New
            Assert.AreEqual("bat_swarm", rules.PlayRound("lunar_spear").theirMove);      // Crescent: first
            Assert.AreEqual("cloak_of_leaves", rules.PlayRound("lunar_spear").theirMove); // Half
            Assert.AreEqual("harvest_glare", rules.PlayRound("lunar_spear").theirMove);   // Full
        }

        [Test]
        public void OverBattle_IgnoresFurtherRounds()
        {
            config.opponentBends = 0;
            var rules = new BattleRules(config, Die(6, 1, 6, 1));
            rules.PlayRound("shadow_step");
            rules.PlayRound("shadow_step");
            Assert.IsTrue(rules.Over);
            int round = rules.Round;
            int mine = rules.MyHearts;
            var outcome = rules.PlayRound("shadow_step");
            Assert.AreEqual(round, rules.Round);
            Assert.AreEqual(mine, rules.MyHearts);
            Assert.AreEqual(0, outcome.myDamage);
            Assert.IsNull(outcome.theirMove);
        }

        [Test]
        public void UnknownMoveId_Throws()
        {
            var rules = new BattleRules(config, Die(1));
            Assert.Throws<ArgumentException>(() => rules.PlayRound("nope"));
        }

        [Test]
        public void UnknownMoveId_StillThrowsAfterTheBattleIsOver()
        {
            config.opponentBends = 0;
            config.hearts = 1;
            var rules = new BattleRules(config, Die(6, 1));
            rules.PlayRound("shadow_step");
            Assert.IsTrue(rules.Over);
            Assert.Throws<ArgumentException>(() => rules.PlayRound("nope"));
        }

        [Test]
        public void RandomConstructor_RollsWithinTheDie()
        {
            var rules = new BattleRules(config, new System.Random(1));
            for (int i = 0; i < 20 && !rules.Over; i++)
            {
                var o = rules.PlayRound("shadow_step");
                Assert.That(o.myRoll, Is.InRange(1, config.dieSides));
            }
        }

        [Test]
        public void Configs_MatchTheBrief()
        {
            Assert.AreEqual("Ch3_Battle", config.talkPrefix);
            Assert.IsTrue(config.loopOnLoss);
            Assert.AreEqual("Someone", config.opponent);
            Assert.AreEqual(3, config.playerMoves.Count);
            var epilogue = MoonBattleConfig.CreateEpilogue();
            try
            {
                Assert.AreEqual("Epi_Battle", epilogue.talkPrefix);
                Assert.AreEqual("Pip", epilogue.opponent);
                Assert.AreEqual(0, epilogue.opponentBends);
                Assert.IsFalse(epilogue.loopOnLoss);
                Assert.IsTrue(epilogue.playerMoves.Exists(m => m.id == "make_it_up" && m.bendsRules));
            }
            finally { UnityEngine.Object.DestroyImmediate(epilogue); }
        }
    }
}
