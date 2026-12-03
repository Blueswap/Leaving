using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.TeaSteeping
{
    [CreateAssetMenu(menuName = "Leaving/Minigames/Tea Steeping Config", fileName = "TeaSteeping_Ch")]
    public class TeaSteepingConfig : MinigameConfig
    {
        [Header("Pouring")]
        [Tooltip("Share of the cup filled per second while interact is held.")]
        [Min(0.01f)] public float pourRate = 0.5f;
        [Tooltip("How far past full a pour may go before it spills, as a share of the cup.")]
        [Min(0.01f)] public float spillMargin = 0.15f;

        [Header("Steeping, in seconds of steep time")]
        [Tooltip("Left this long, the cup is judged too strong without a press.")]
        [Min(0.1f)] public float overSteepTime = 8f;
        [Tooltip("Steep time gained per real second. Above 1 the window passes faster.")]
        [Min(0.01f)] public float timerScale = 1f;

        [Header("Levels")]
        [Tooltip("One per step from Yarn, in order. Each has its own steep window.")]
        public List<TeaLevel> levels = new List<TeaLevel>();
        [Tooltip("Cups laid out on the table. Cups a level does not use stay untouched.")]
        [Min(1)] public int cupsShown = 2;

        [Header("Company")]
        [Tooltip("Someone's hoof slides cups in, taps the table while waiting and can steady a cup.")]
        public bool companionHands;
        [Tooltip("The hoof steadies one over-pour, once, instead of it spilling.")]
        public bool hoofSavesSpill;

        [Header("Colour")]
        [Tooltip("1 shows the full change from pale to dark; lower values keep the colours closer together.")]
        [Range(0f, 1f)] public float colorCueStrength = 1f;
        [Tooltip("Steep time at which the tea reaches its darkest colour.")]
        [Min(0.1f)] public float darkestAt = 7f;

        /// <summary>A new config with Chapter 4's numbers: three levels with Someone's hoof, the last with two cups.</summary>
        public static TeaSteepingConfig CreateChapter4()
        {
            var config = CreateInstance<TeaSteepingConfig>();
            config.ApplyChapter4();
            return config;
        }

        /// <summary>A new config with Chapter 5's numbers: brewed alone, one level, a subtler colour and a shorter window.</summary>
        public static TeaSteepingConfig CreateChapter5()
        {
            var config = CreateInstance<TeaSteepingConfig>();
            config.ApplyChapter5();
            return config;
        }

        /// <summary>Sets Chapter 4's levels and flags in place.</summary>
        public void ApplyChapter4()
        {
            levels = new List<TeaLevel> { new TeaLevel(3f, 5f), new TeaLevel(3f, 5f), new TeaLevel(3f, 5f, 3.4f, 4.8f) };
            cupsShown = 2;
            companionHands = true;
            hoofSavesSpill = true;
        }

        /// <summary>Sets Chapter 5's level and flags in place.</summary>
        public void ApplyChapter5()
        {
            levels = new List<TeaLevel> { new TeaLevel(3.4f, 4.8f) };
            cupsShown = 2;
            companionHands = false;
            hoofSavesSpill = false;
            colorCueStrength = 0.6f;
        }
    }
}
