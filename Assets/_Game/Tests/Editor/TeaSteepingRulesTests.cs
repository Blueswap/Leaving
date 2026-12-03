using Leaving.Minigames.TeaSteeping;
using NUnit.Framework;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>The tea-steeping rules, without a scene.</summary>
    public class TeaSteepingRulesTests
    {
        TeaSteepingConfig config;

        [SetUp]
        public void Make() => config = TeaSteepingConfig.CreateChapter4();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(config);

        TeaLevel Level(int index = 0) => config.levels[index];

        TeaCup NewCup(int level = 0, bool second = false) => new TeaCup(config, Level(level), second);

        /// <summary>A cup poured to exactly full and let go, so it is steeping.</summary>
        TeaCup FullCup()
        {
            TeaCup cup = NewCup();
            cup.Pour(2f);
            cup.Release();
            return cup;
        }

        // ---------------------------------------------------------------- cup

        [Test]
        public void Pouring_FillsAtThePourRate_AndKeepsPouringUntilReleased()
        {
            TeaCup cup = NewCup();
            cup.Pour(1f);
            Assert.AreEqual(0.5f, cup.Fill, 1e-4f);
            Assert.AreEqual(CupPhase.Pouring, cup.Phase);
            cup.Pour(1f);
            Assert.AreEqual(1f, cup.Fill, 1e-4f);
            Assert.AreEqual(CupPhase.Pouring, cup.Phase, "Full is not steeping until the pour is let go.");
        }

        [Test]
        public void Pour_PastFullPlusMargin_Spills()
        {
            TeaCup cup = NewCup();
            cup.Pour(2.2f);
            Assert.AreEqual(CupPhase.Pouring, cup.Phase);
            Assert.AreEqual(1.1f, cup.Fill, 1e-4f);
            cup.Pour(0.2f);
            Assert.AreEqual(CupPhase.Judged, cup.Phase);
            Assert.AreEqual(CupResult.Spilled, cup.Result);
            Assert.AreEqual(1f + config.spillMargin, cup.Fill, 1e-4f);
        }

        [Test]
        public void Release_BeforeFull_KeepsPouring()
        {
            TeaCup cup = NewCup();
            cup.Pour(1f);
            cup.Release();
            Assert.AreEqual(CupPhase.Pouring, cup.Phase);
            cup.Pour(0.5f);
            Assert.AreEqual(0.75f, cup.Fill, 1e-4f);
        }

        [Test]
        public void Release_AtFull_StartsSteeping()
        {
            TeaCup cup = NewCup();
            cup.Pour(2f);
            cup.Release();
            Assert.AreEqual(CupPhase.Steeping, cup.Phase);
            Assert.AreEqual(1f, cup.Fill, 1e-4f);
        }

        [Test]
        public void Release_AtFullPlusALittle_StillSteeps()
        {
            TeaCup cup = NewCup();
            cup.Pour(2.2f);
            cup.Release();
            Assert.AreEqual(CupPhase.Steeping, cup.Phase);
        }

        [Test]
        public void ArmedSteady_SavesOneSpill_ThenSteeps()
        {
            TeaCup cup = NewCup();
            cup.ArmSteady();
            cup.Pour(3f);
            Assert.AreEqual(CupPhase.Steeping, cup.Phase);
            Assert.AreEqual(1f, cup.Fill, 1e-4f);
            Assert.IsTrue(cup.Steadied);
            Assert.AreEqual(CupResult.None, cup.Result);
        }

        [Test]
        public void Steady_NotArmed_LetsTheSpillHappen()
        {
            TeaCup cup = NewCup();
            cup.Pour(3f);
            Assert.AreEqual(CupResult.Spilled, cup.Result);
            Assert.IsFalse(cup.Steadied);
        }

        [Test]
        public void HalfFullCup_DoesNotSteep_OrLift()
        {
            TeaCup cup = NewCup();
            cup.Pour(1f);
            cup.Steep(4f);
            cup.Lift();
            Assert.AreEqual(0f, cup.SteepTime);
            Assert.AreEqual(CupPhase.Pouring, cup.Phase);
        }

        [Test]
        public void Lift_UsesTheLevelsWindow()
        {
            // Level 3's second cup has the narrower 3.4 to 4.8 window; level 1 has 3 to 5.
            TeaCup first = NewCup(2);
            TeaCup second = NewCup(2, second: true);
            foreach (TeaCup cup in new[] { first, second })
            {
                cup.Pour(2f);
                cup.Release();
                cup.Steep(3.2f);
                cup.Lift();
            }
            Assert.AreEqual(CupResult.JustRight, first.Result);
            Assert.AreEqual(CupResult.TooWeak, second.Result);
        }

        [Test]
        public void Chapter4_HasThreeLevels_LastWithTwoCups()
        {
            Assert.AreEqual(3, config.levels.Count);
            Assert.IsFalse(config.levels[0].twoCups);
            Assert.IsFalse(config.levels[1].twoCups);
            TeaLevel last = config.levels[2];
            Assert.IsTrue(last.twoCups);
            Assert.AreEqual(3f, last.steepWindowMin);
            Assert.AreEqual(5f, last.steepWindowMax);
            Assert.AreEqual(3.4f, last.secondCupWindowMin);
            Assert.AreEqual(4.8f, last.secondCupWindowMax);
            Assert.IsTrue(config.companionHands);
            Assert.IsTrue(config.hoofSavesSpill);
            Assert.AreEqual(2, config.cupsShown);
            Assert.AreEqual(0.15f, config.spillMargin, 1e-5f);
        }

        [Test]
        public void Chapter5_OneLevel_NoHands()
        {
            TeaSteepingConfig alone = TeaSteepingConfig.CreateChapter5();
            Assert.AreEqual(1, alone.levels.Count);
            Assert.IsFalse(alone.levels[0].twoCups);
            Assert.AreEqual(3.4f, alone.levels[0].steepWindowMin);
            Assert.AreEqual(4.8f, alone.levels[0].steepWindowMax);
            Assert.IsFalse(alone.companionHands);
            Assert.IsFalse(alone.hoofSavesSpill);
            Assert.AreEqual(2, alone.cupsShown);
            Assert.AreEqual(0.6f, alone.colorCueStrength, 1e-5f);
            Object.DestroyImmediate(alone);
        }

        [TestCase(2.9f, CupResult.TooWeak)]
        [TestCase(3f, CupResult.JustRight)]
        [TestCase(4f, CupResult.JustRight)]
        [TestCase(5f, CupResult.JustRight)]
        [TestCase(5.1f, CupResult.TooStrong)]
        public void Lifting_JudgesBySteepTime(float seconds, CupResult expected)
        {
            TeaCup cup = FullCup();
            cup.Steep(seconds);
            cup.Lift();
            Assert.AreEqual(CupPhase.Judged, cup.Phase);
            Assert.AreEqual(expected, cup.Result);
        }

        [Test]
        public void LeftTooLong_IsJudgedTooStrong_WithoutALift()
        {
            TeaCup cup = FullCup();
            cup.Steep(7.9f);
            Assert.AreEqual(CupPhase.Steeping, cup.Phase);
            cup.Steep(0.2f);
            Assert.AreEqual(CupPhase.Judged, cup.Phase);
            Assert.AreEqual(CupResult.TooStrong, cup.Result);
        }

        [Test]
        public void TimerScale_SpeedsUpSteeping()
        {
            config.timerScale = 2f;
            TeaCup cup = FullCup();
            cup.Steep(2f);
            Assert.AreEqual(4f, cup.SteepTime, 1e-4f);
        }

        [Test]
        public void Darkness_RisesWithSteepTime_UpToOne()
        {
            TeaCup cup = FullCup();
            Assert.AreEqual(0f, cup.Darkness);
            cup.Steep(3.5f);
            Assert.AreEqual(0.5f, cup.Darkness, 1e-4f);
            config.overSteepTime = 100f;
            cup.Steep(10f);
            Assert.AreEqual(1f, cup.Darkness);
        }

        [Test]
        public void Tint_WithAWeakerCue_KeepsColoursCloser()
        {
            Color pale = Color.white, dark = Color.black;
            float full = TeaCup.Tint(0f, 1f, pale, dark).r - TeaCup.Tint(1f, 1f, pale, dark).r;
            float subtle = TeaCup.Tint(0f, 0.6f, pale, dark).r - TeaCup.Tint(1f, 0.6f, pale, dark).r;
            Assert.AreEqual(1f, full, 1e-4f);
            Assert.AreEqual(0.6f, subtle, 1e-4f);
        }
    }
}
