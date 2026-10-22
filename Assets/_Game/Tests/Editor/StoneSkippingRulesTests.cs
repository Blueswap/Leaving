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

        StoneSkippingConfig Clear()
        {
            config.obstacles = new List<Obstacle>();
            return config;
        }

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

        // ---------------------------------------------------------------- StonePath, open water

        [Test]
        public void OpenWater_ScoresTheSkips_WithShrinkingArcs()
        {
            ThrowResult result = StonePath.Resolve(0.7f, 15f, Clear(), 0f);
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
            StoneArc flat = StonePath.Resolve(1f, 15f, Clear(), 0f).Arcs[0];
            StoneArc steep = StonePath.Resolve(1f, 20f, Clear(), 0f).Arcs[0];
            Assert.AreEqual(flat.EndX - flat.StartX, steep.EndX - steep.StartX, 1e-4f);
            Assert.Greater(steep.Peak, flat.Peak);
            Assert.AreEqual(3.5f * Mathf.Tan(15f * Mathf.Deg2Rad) / 4f, flat.Peak, 1e-4f);
        }

        [Test]
        public void ZeroPower_ScoresZero_WithNoArcs()
        {
            ThrowResult result = StonePath.Resolve(0f, 15f, Clear(), 0f);
            Assert.AreEqual(0, result.Score);
            Assert.AreEqual(ThrowEnd.Sank, result.End);
            Assert.AreEqual(0, result.Arcs.Count);
        }

        // ---------------------------------------------------------------- obstacles

        [Test]
        public void Rock_StopsATouchOnIt_WithTheSkipsBefore()
        {
            Clear().obstacles.Add(Obstacle.Rock(5.22f, 0.4f));
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Rock, result.End);
            Assert.AreEqual(1, result.Score, "Touch 2 lands on the rock; one skip before it counts.");
            Assert.AreEqual(5.22f, result.StopX, 1e-3f);
        }

        [Test]
        public void Rock_BetweenTouches_IsFlownOver()
        {
            Clear().obstacles.Add(Obstacle.Rock(4f, 0.4f));
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Sank, result.End);
            Assert.AreEqual(5, result.Score);
        }

        [Test]
        public void Driftwood_DependsOnTheReleaseTime_AndWraps()
        {
            Clear().obstacles.Add(Obstacle.Driftwood(12f, 1.4f));
            Obstacle wood = config.obstacles[0];
            Assert.AreEqual(12f, StonePath.DriftwoodX(wood, 0f, config), 1e-4f);
            Assert.AreEqual(1f, StonePath.DriftwoodX(wood, 25f / 3f, config), 1e-3f, "12 + 5 = 17 wraps to 1.");

            Assert.AreEqual(ThrowEnd.Sank, StonePath.Resolve(0.9f, 15f, config, 2f).End);
            ThrowResult caught = StonePath.Resolve(0.9f, 15f, config, 11.5f);
            Assert.AreEqual(ThrowEnd.Driftwood, caught.End);
            Assert.AreEqual(0, caught.Score);
        }

        [Test]
        public void Branch_KnocksALowArc_AndLetsAHighOnePass()
        {
            Clear().obstacles.Add(Obstacle.Branch(7.4f, 0.18f, 0.09f));
            ThrowResult low = StonePath.Resolve(0.7f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Branch, low.End);
            Assert.AreEqual(3, low.Score, "Knocked during arc 3, after three touches.");
            Assert.AreEqual(7.4f, low.StopX, 1e-4f);
            Assert.Greater(low.LastArcFraction, 0f);
            Assert.Less(low.LastArcFraction, 1f);

            ThrowResult high = StonePath.Resolve(0.9f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Sank, high.End);
        }

        [Test]
        public void Branch_StopsATouchOnItsFootprint()
        {
            Clear().obstacles.Add(Obstacle.Branch(5.22f, 0.18f, 0f));
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Branch, result.End);
            Assert.AreEqual(1, result.Score);
        }

        [Test]
        public void FirstObstacleAlongThePath_Wins()
        {
            // Listed out of order: the rock (touch 3) comes after the branch (during arc 1).
            Clear().obstacles.Add(Obstacle.Rock(7.08f, 0.4f));
            config.obstacles.Add(Obstacle.Branch(4f, 0.1f, 0.5f));
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Branch, result.End);
            Assert.AreEqual(1, result.Score);
        }

        // ---------------------------------------------------------------- Chapter 2 layout

        [Test]
        public void Chapter2_MediumFlatThrow_ClearsTheRock_ButNotTheBranch()
        {
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Branch, result.End);
            Assert.AreEqual(3, result.Score);
        }

        [Test]
        public void Chapter2_MediumSteepThrow_ClearsTheBranch()
        {
            ThrowResult result = StonePath.Resolve(0.7f, 30f, config, 0f);
            Assert.AreNotEqual(ThrowEnd.Branch, result.End);
            Assert.AreEqual(2, result.Score);
        }

        [Test]
        public void Chapter2_FullPower_ClearsTheRock()
        {
            // Holding until the bar is full is the natural throw; with the driftwood away it must not be punished.
            config.obstacles.RemoveAll(obstacle => obstacle.kind == ObstacleKind.Driftwood);
            foreach (float angle in new[] { 10f, 15f, 20f })
            {
                ThrowResult result = StonePath.Resolve(1f, angle, config, 0f);
                Assert.AreEqual(ThrowEnd.Sank, result.End, $"Full power at {angle} degrees.");
                Assert.GreaterOrEqual(result.Score, 4, $"Full power at {angle} degrees.");
            }
        }

        [Test]
        public void Chapter2_WeakThrow_ClacksOnTheRock()
        {
            ThrowResult result = StonePath.Resolve(0.35f, 15f, config, 0f);
            Assert.AreEqual(ThrowEnd.Rock, result.End);
            Assert.AreEqual(1, result.Score);
        }

        [Test]
        public void Chapter2_BestThrow_IsWonOrCaughtByTheDriftwood()
        {
            Assert.AreEqual(6, StonePath.Resolve(0.9f, 15f, config, 2f).Score);
            Assert.AreEqual(ThrowEnd.Driftwood, StonePath.Resolve(0.9f, 15f, config, 11.5f).End);
        }

        [Test]
        public void Chapter2_Demo_ClearsEverything()
        {
            // Someone stands 1.4 to the right of the player's throw spot.
            ThrowResult demo = StonePath.Resolve(0.75f, 15f, config, 1f, 1.4f);
            Assert.AreEqual(ThrowEnd.Sank, demo.End);
            Assert.AreEqual(5, demo.Score);
        }
    }
}
