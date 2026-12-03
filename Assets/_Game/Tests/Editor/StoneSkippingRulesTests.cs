using System.Collections.Generic;
using Leaving.Minigames.StoneSkipping;
using NUnit.Framework;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>The stone-skipping rules, without a scene.</summary>
    public class StoneSkippingRulesTests
    {
        StoneSkippingConfig config;

        [SetUp]
        public void Make() => config = StoneSkippingConfig.CreateChapter2();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(config);

        static readonly List<Obstacle> Open = new List<Obstacle>();

        static ThrowResult Throw(StoneSkippingConfig config, IReadOnlyList<Obstacle> obstacles, float power, float angle, float clock = 0f) =>
            StonePath.Resolve(power, angle, config, obstacles, clock);

        // ---------------------------------------------------------------- SkipThrow

        [Test]
        public void Quality_IsOneAtTheIdealAngle_AndZeroFromTheToleranceOut()
        {
            Assert.AreEqual(1f, SkipThrow.Quality(15f, 15f, 25f), 1e-5f);
            Assert.AreEqual(0.6f, SkipThrow.Quality(25f, 15f, 25f), 1e-5f);
            Assert.AreEqual(0.6f, SkipThrow.Quality(5f, 15f, 25f), 1e-5f);
            Assert.AreEqual(0f, SkipThrow.Quality(40f, 15f, 25f), 1e-5f);
            Assert.AreEqual(0f, SkipThrow.Quality(45f, 15f, 25f), 1e-5f);
        }

        [Test]
        public void Skips_RoundHalfAwayFromZero()
        {
            Assert.AreEqual(4, SkipThrow.Skips(0.5f, 1f, 7));   // 3.5
            Assert.AreEqual(5, SkipThrow.Skips(0.75f, 1f, 7));  // 5.25
            Assert.AreEqual(7, SkipThrow.Skips(1f, 1f, 7));
            Assert.AreEqual(0, SkipThrow.Skips(0f, 1f, 7));
            Assert.AreEqual(0, SkipThrow.Skips(1f, 0f, 7));
        }

        // ---------------------------------------------------------------- ThrowAim

        [Test]
        public void Aim_TiltMovesTheAngle_WithinItsRange()
        {
            var aim = new ThrowAim(config);
            Assert.AreEqual(15f, aim.Angle, 1e-4f);
            aim.Tick(0.5f, 1f, false);
            Assert.AreEqual(30f, aim.Angle, 1e-4f);
            aim.Tick(10f, 1f, false);
            Assert.AreEqual(45f, aim.Angle, 1e-4f);
            aim.Tick(10f, -1f, false);
            Assert.AreEqual(5f, aim.Angle, 1e-4f);
        }

        [Test]
        public void Aim_PowerRisesOnlyWhileHeld_AndStopsAtFull()
        {
            var aim = new ThrowAim(config);
            aim.Tick(1f, 0f, false);
            Assert.AreEqual(0f, aim.Power);
            Assert.IsFalse(aim.Charging);
            aim.Tick(0.5f, 0f, true);
            Assert.AreEqual(0.4f, aim.Power, 1e-4f);
            Assert.IsTrue(aim.Charging);
            aim.Tick(5f, 0f, true);
            Assert.AreEqual(1f, aim.Power, 1e-4f);
            aim.Reset();
            Assert.AreEqual(0f, aim.Power);
            Assert.AreEqual(15f, aim.Angle, 1e-4f);
            Assert.IsFalse(aim.Charging);
        }

        // ---------------------------------------------------------------- Judge

        [Test]
        public void Judge_SumReachesTarget_Wins()
        {
            Assert.AreEqual(7, config.targetTotal);
            Assert.IsTrue(config.Judge(new[] { 3, 2, 2 }));
            Assert.IsFalse(config.Judge(new[] { 2, 2, 2 }));
        }

        [Test]
        public void Judge_OneGreatThrow_Wins()
        {
            Assert.IsTrue(config.Judge(new[] { 4, 0, 0 }));
            Assert.IsFalse(config.Judge(new[] { 3, 0, 0 }));
        }

        // ---------------------------------------------------------------- StonePath, open water

        [Test]
        public void OpenWater_ScoresTheSkips_WithShrinkingArcs()
        {
            ThrowResult result = Throw(config, Open, 0.7f, 15f);
            Assert.AreEqual(5, result.Score);
            Assert.AreEqual(ThrowEnd.Sank, result.End);
            Assert.AreEqual(5, result.Arcs.Count);
            Assert.AreEqual(2.9f, result.Arcs[0].EndX - result.Arcs[0].StartX, 1e-4f);
            for (int i = 1; i < result.Arcs.Count; i++)
            {
                Assert.AreEqual(result.Arcs[i - 1].EndX, result.Arcs[i].StartX, 1e-4f, "Arcs join.");
                float previous = result.Arcs[i - 1].EndX - result.Arcs[i - 1].StartX;
                Assert.AreEqual(previous * 0.8f, result.Arcs[i].EndX - result.Arcs[i].StartX, 1e-4f);
                Assert.AreEqual(result.Arcs[i - 1].Peak * 0.8f, result.Arcs[i].Peak, 1e-4f);
                Assert.AreEqual(0f, result.Arcs[i].StartHeight);
            }
            Assert.AreEqual(1f, result.Arcs[0].StartHeight, 1e-4f, "Arc 0 starts at the hand.");
            Assert.AreEqual(2.9f / 7f, result.Arcs[0].Duration, 1e-4f);
        }

        [Test]
        public void SteeperAngle_GivesHigherArcs_OfTheSameLength()
        {
            StoneArc flat = Throw(config, Open, 1f, 15f).Arcs[0];
            StoneArc steep = Throw(config, Open, 1f, 20f).Arcs[0];
            Assert.AreEqual(flat.EndX - flat.StartX, steep.EndX - steep.StartX, 1e-4f);
            Assert.Greater(steep.Peak, flat.Peak);
            Assert.AreEqual(3.5f * Mathf.Tan(15f * Mathf.Deg2Rad) / 4f, flat.Peak, 1e-4f);
        }

        [Test]
        public void ZeroPower_ScoresZero_WithNoArcs()
        {
            ThrowResult result = Throw(config, Open, 0f, 15f);
            Assert.AreEqual(0, result.Score);
            Assert.AreEqual(ThrowEnd.Sank, result.End);
            Assert.AreEqual(0, result.Arcs.Count);
        }

        // ---------------------------------------------------------------- obstacles

        [Test]
        public void Resolve_UsesGivenObstacles_NotConfig()
        {
            // A rock at 5.22 stops the second touch of this throw; the same throw through an empty list is clear.
            var rock = new List<Obstacle> { Obstacle.Rock(5.22f, 0.4f) };
            config.throws[0] = new ThrowSetup(Obstacle.Rock(100f, 0.4f));
            Assert.AreEqual(ThrowEnd.Rock, Throw(config, rock, 0.7f, 15f).End);
            Assert.AreEqual(ThrowEnd.Sank, Throw(config, Open, 0.7f, 15f).End);
        }

        [Test]
        public void Rock_StopsATouchOnIt_WithTheSkipsBefore()
        {
            ThrowResult result = Throw(config, new[] { Obstacle.Rock(5.22f, 0.4f) }, 0.7f, 15f);
            Assert.AreEqual(ThrowEnd.Rock, result.End);
            Assert.AreEqual(1, result.Score, "Touch 2 lands on the rock; one skip before it counts.");
            Assert.AreEqual(5.22f, result.StopX, 1e-3f);
        }

        [Test]
        public void Rock_BetweenTouches_IsFlownOver()
        {
            ThrowResult result = Throw(config, new[] { Obstacle.Rock(4f, 0.4f) }, 0.7f, 15f);
            Assert.AreEqual(ThrowEnd.Sank, result.End);
            Assert.AreEqual(5, result.Score);
        }

        [Test]
        public void Driftwood_DependsOnTheReleaseTime_AndWraps()
        {
            Obstacle wood = Obstacle.Driftwood(12f, 1.4f);
            var woods = new[] { wood };
            Assert.AreEqual(12f, StonePath.DriftwoodX(wood, 0f, config), 1e-4f);
            Assert.AreEqual(1f, StonePath.DriftwoodX(wood, 25f / 3f, config), 1e-3f, "12 + 5 = 17 wraps to 1.");

            Assert.AreEqual(ThrowEnd.Sank, Throw(config, woods, 0.9f, 15f, 2f).End);
            ThrowResult caught = Throw(config, woods, 0.9f, 15f, 11.5f);
            Assert.AreEqual(ThrowEnd.Driftwood, caught.End);
            Assert.AreEqual(0, caught.Score);
        }

        [Test]
        public void Branch_KnocksALowArc_AndLetsAHighOnePass()
        {
            var branch = new[] { Obstacle.Branch(7.4f, 0.18f, 0.09f) };
            ThrowResult low = Throw(config, branch, 0.7f, 15f);
            Assert.AreEqual(ThrowEnd.Branch, low.End);
            Assert.AreEqual(3, low.Score, "Knocked during arc 3, after three touches.");
            Assert.AreEqual(7.4f, low.StopX, 1e-4f);
            Assert.Greater(low.LastArcFraction, 0f);
            Assert.Less(low.LastArcFraction, 1f);

            Assert.AreEqual(ThrowEnd.Sank, Throw(config, branch, 0.9f, 15f).End);
        }

        [Test]
        public void Branch_StopsATouchOnItsFootprint()
        {
            ThrowResult result = Throw(config, new[] { Obstacle.Branch(5.22f, 0.18f, 0f) }, 0.7f, 15f);
            Assert.AreEqual(ThrowEnd.Branch, result.End);
            Assert.AreEqual(1, result.Score);
        }

        [Test]
        public void FirstObstacleAlongThePath_Wins()
        {
            // Listed out of order: the rock (touch 3) comes after the branch (during arc 1).
            var both = new[] { Obstacle.Rock(7.08f, 0.4f), Obstacle.Branch(4f, 0.1f, 0.5f) };
            ThrowResult result = Throw(config, both, 0.7f, 15f);
            Assert.AreEqual(ThrowEnd.Branch, result.End);
            Assert.AreEqual(1, result.Score);
        }

        // ---------------------------------------------------------------- the three layouts

        [Test]
        public void Chapter2_HasThreeSetups_AndChapter4HasOneMoreObstacleEach()
        {
            var ch4 = StoneSkippingConfig.CreateChapter4();
            try
            {
                Assert.AreEqual(3, config.throws.Count);
                Assert.AreEqual(3, ch4.throws.Count);
                for (int i = 0; i < 3; i++)
                    Assert.AreEqual(config.throws[i].obstacles.Count + 1, ch4.throws[i].obstacles.Count, $"Setup {i + 1}.");
                Assert.AreEqual(1, config.throws[0].obstacles.Count);
                Assert.AreEqual(2, config.throws[1].obstacles.Count);
                Assert.AreEqual(3, config.throws[2].obstacles.Count);
                Assert.AreEqual(6, ch4.targetTotal);
                Assert.IsFalse(ch4.companionDemo);
                Assert.AreEqual("Ch2_Stones", config.talkPrefix);
                Assert.AreEqual("Ch4_Stones", ch4.talkPrefix);
            }
            finally
            {
                Object.DestroyImmediate(ch4);
            }
        }

        [Test]
        public void Chapter2_Setup1_MediumFlatThrowClearsTheRock_AWeakOneClacksOnIt()
        {
            List<Obstacle> rock = config.throws[0].obstacles;
            Assert.AreEqual(ThrowEnd.Sank, Throw(config, rock, 0.7f, 15f).End);
            ThrowResult weak = Throw(config, rock, 0.35f, 15f);
            Assert.AreEqual(ThrowEnd.Rock, weak.End);
            Assert.AreEqual(1, weak.Score);
        }

        [Test]
        public void Chapter2_Setup2_TheDriftwoodDecidesIt_ByWhenYouLetGo()
        {
            List<Obstacle> drift = config.throws[1].obstacles;
            bool sawClear = false, sawCaught = false;
            for (float clock = 0f; clock < 40f; clock += 0.25f)
            {
                ThrowEnd end = Throw(config, drift, 0.9f, 15f, clock).End;
                sawClear |= end == ThrowEnd.Sank;
                sawCaught |= end == ThrowEnd.Driftwood;
            }
            Assert.IsTrue(sawClear, "There is a gap to throw through.");
            Assert.IsTrue(sawCaught, "Bad timing is caught by the driftwood.");
        }

        [Test]
        public void Chapter2_Setup3_AFlatMediumThrowIsKnockedByTheBranch()
        {
            ThrowResult result = Throw(config, config.throws[2].obstacles, 0.7f, 15f);
            Assert.AreEqual(ThrowEnd.Branch, result.End);
        }

        [Test]
        public void EverySetup_CanBeWon_ByAGreatThrow_InChapters2And4()
        {
            var ch4 = StoneSkippingConfig.CreateChapter4();
            try
            {
                foreach (StoneSkippingConfig each in new[] { config, ch4 })
                    for (int setup = 0; setup < 3; setup++)
                    {
                        int best = 0;
                        for (float clock = 0f; clock < 40f; clock += 0.25f)
                            for (float power = 0.3f; power <= 1f; power += 0.05f)
                                for (float angle = 5f; angle <= 45f; angle += 1f)
                                    best = Mathf.Max(best, Throw(each, each.throws[setup].obstacles, power, angle, clock).Score);
                        Assert.GreaterOrEqual(best, each.singleThrowWin, $"{each.talkPrefix} setup {setup + 1} has no winning throw.");
                    }
            }
            finally
            {
                Object.DestroyImmediate(ch4);
            }
        }

        [Test]
        public void Chapter2_Demo_ClearsTheFirstSetup()
        {
            // Someone stands just behind the player's throw spot.
            ThrowResult demo = StonePath.Resolve(0.75f, 15f, config, config.throws[0].obstacles, 1f, -1f);
            Assert.AreEqual(ThrowEnd.Sank, demo.End);
            Assert.AreEqual(5, demo.Score);
        }
    }
}
