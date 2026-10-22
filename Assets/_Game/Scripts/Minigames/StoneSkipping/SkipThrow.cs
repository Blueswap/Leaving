using System;
using UnityEngine;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>How well a throw is angled, and how many times it would skip on open water.</summary>
    public static class SkipThrow
    {
        /// <summary>1 at the ideal angle, falling to 0 at the tolerance and beyond.</summary>
        public static float Quality(float angle, float idealAngle, float tolerance) =>
            Mathf.Clamp01(1f - Mathf.Abs(angle - idealAngle) / tolerance);

        public static int Skips(float power, float quality, int maxSkips) =>
            (int)Math.Round(power * quality * maxSkips, MidpointRounding.AwayFromZero);
    }
}
