using UnityEngine;

namespace Leaving.Minigames.TeaSteeping
{
    [CreateAssetMenu(menuName = "Leaving/Minigames/Tea Steeping Config", fileName = "TeaSteeping_Ch")]
    public class TeaSteepingConfig : MinigameConfig
    {
        [Header("Pouring")]
        [Tooltip("Share of the cup filled per second while interact is held.")]
        [Min(0.01f)] public float pourRate = 0.5f;

        [Header("Steeping, in seconds of steep time")]
        [Tooltip("Lifting the leaves before this is too weak.")]
        [Min(0f)] public float steepWindowMin = 3f;
        [Tooltip("Lifting the leaves after this is too strong.")]
        [Min(0f)] public float steepWindowMax = 5f;
        [Tooltip("Left this long, the cup is judged too strong without a press.")]
        [Min(0.1f)] public float overSteepTime = 8f;
        [Tooltip("Steep time gained per real second. Above 1 the window passes faster.")]
        [Min(0.01f)] public float timerScale = 1f;

        [Header("Cups")]
        [Tooltip("Cups that must succeed in a row. A miss starts the run again from the first cup.")]
        [Min(1)] public int cupsRequired = 2;
        [Tooltip("Cups laid out on the table. Cups past the required ones stay untouched.")]
        [Min(1)] public int cupsShown = 2;
        [Tooltip("Misses before the minigame is lost. 0 never loses.")]
        [Min(0)] public int missesAllowed = 3;

        [Header("Colour")]
        [Tooltip("1 shows the full change from pale to dark; lower values keep the colours closer together.")]
        [Range(0f, 1f)] public float colorCueStrength = 1f;
        [Tooltip("Steep time at which the tea reaches its darkest colour.")]
        [Min(0.1f)] public float darkestAt = 7f;

        /// <summary>A new config with Chapter 4's numbers: two cups, brewed together.</summary>
        public static TeaSteepingConfig CreateChapter4() => CreateInstance<TeaSteepingConfig>();

        /// <summary>
        /// A new config with Chapter 5's numbers: brewed alone, two cups laid out but one needed, a subtler colour
        /// and a shorter window.
        /// </summary>
        public static TeaSteepingConfig CreateChapter5()
        {
            var config = CreateInstance<TeaSteepingConfig>();
            config.steepWindowMin = 3.4f;
            config.steepWindowMax = 4.8f;
            config.cupsRequired = 1;
            config.cupsShown = 2;
            config.missesAllowed = 0;
            config.colorCueStrength = 0.6f;
            return config;
        }
    }
}
