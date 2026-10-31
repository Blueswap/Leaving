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

        TeaCup FullCup()
        {
            var cup = new TeaCup(config);
            cup.Pour(10f);
            return cup;
        }

        // ---------------------------------------------------------------- cup

        [Test]
        public void Pouring_FillsAtThePourRate_AndStartsSteepingWhenFull()
        {
            var cup = new TeaCup(config);
            cup.Pour(1f);
            Assert.AreEqual(0.5f, cup.Fill, 1e-4f);
            Assert.AreEqual(CupPhase.Pouring, cup.Phase);
            cup.Pour(1.5f);
            Assert.AreEqual(1f, cup.Fill);
            Assert.AreEqual(CupPhase.Steeping, cup.Phase);
        }

        [Test]
        public void HalfFullCup_DoesNotSteep_OrLift()
        {
            var cup = new TeaCup(config);
            cup.Pour(1f);
            cup.Steep(4f);
            cup.Lift();
            Assert.AreEqual(0f, cup.SteepTime);
            Assert.AreEqual(CupPhase.Pouring, cup.Phase);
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

        // ---------------------------------------------------------------- round

        [Test]
        public void TwoGoodCupsInARow_Win()
        {
            var round = new TeaRound(2, 3);
            round.Record(true);
            Assert.AreEqual(1, round.CupIndex);
            Assert.IsFalse(round.Over);
            round.Record(true);
            Assert.IsTrue(round.Won);
        }

        [Test]
        public void AMissOnTheSecondCup_RestartsThePair()
        {
            var round = new TeaRound(2, 3);
            round.Record(true);
            round.Record(false);
            Assert.AreEqual(0, round.CupIndex);
            Assert.AreEqual(0, round.Streak);
            Assert.AreEqual(1, round.Misses);
            Assert.IsFalse(round.Over);
        }

        [Test]
        public void ThreeMisses_Lose()
        {
            var round = new TeaRound(2, 3);
            round.Record(false);
            round.Record(true);
            round.Record(false);
            Assert.IsFalse(round.Lost);
            round.Record(false);
            Assert.IsTrue(round.Lost);
        }

        [Test]
        public void NoMissLimit_NeverLoses()
        {
            var round = new TeaRound(1, 0);
            for (int i = 0; i < 20; i++)
                round.Record(false);
            Assert.IsFalse(round.Over);
        }

        [Test]
        public void Chapter5_OneGoodCupWins_AndTheSecondCupIsNeverStarted()
        {
            TeaSteepingConfig alone = TeaSteepingConfig.CreateChapter5();
            var round = new TeaRound(alone.cupsRequired, alone.missesAllowed);
            round.Record(true);
            Assert.IsTrue(round.Won);
            Assert.AreEqual(0, round.CupIndex);
            Assert.AreEqual(2, alone.cupsShown);
            Assert.Less(alone.steepWindowMax - alone.steepWindowMin, config.steepWindowMax - config.steepWindowMin);
            Assert.Less(alone.colorCueStrength, config.colorCueStrength);
            Object.DestroyImmediate(alone);
        }
    }
}
