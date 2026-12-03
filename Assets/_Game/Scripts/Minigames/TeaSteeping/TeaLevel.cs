using System;
using UnityEngine;

namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>One cup-making level: the window the leaves must come out in, and whether a second cup brews with it.</summary>
    [Serializable]
    public class TeaLevel
    {
        [Tooltip("Lifting the leaves before this is too weak, in seconds of steep time.")]
        [Min(0f)] public float steepWindowMin = 3f;
        [Tooltip("Lifting the leaves after this is too strong.")]
        [Min(0f)] public float steepWindowMax = 5f;
        [Tooltip("Two cups are brewed together, poured in turn.")]
        public bool twoCups;
        [Min(0f)] public float secondCupWindowMin = 3f;
        [Min(0f)] public float secondCupWindowMax = 5f;

        public TeaLevel() { }

        public TeaLevel(float min, float max)
        {
            steepWindowMin = min;
            steepWindowMax = max;
        }

        public TeaLevel(float min, float max, float secondMin, float secondMax) : this(min, max)
        {
            twoCups = true;
            secondCupWindowMin = secondMin;
            secondCupWindowMax = secondMax;
        }
    }
}
