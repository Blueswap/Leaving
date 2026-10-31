namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>
    /// Counts cups across a round: enough good cups in a row wins, a miss starts again from the first cup, and
    /// too many misses lose.
    /// </summary>
    public sealed class TeaRound
    {
        readonly int cupsRequired;
        readonly int missesAllowed;

        /// <summary>The cup on the table being brewed now, from 0.</summary>
        public int CupIndex { get; private set; }
        /// <summary>Good cups in a row so far.</summary>
        public int Streak { get; private set; }
        public int Misses { get; private set; }
        public bool Won => Streak >= cupsRequired;
        public bool Lost => !Won && missesAllowed > 0 && Misses >= missesAllowed;
        public bool Over => Won || Lost;

        public TeaRound(int cupsRequired, int missesAllowed)
        {
            this.cupsRequired = cupsRequired;
            this.missesAllowed = missesAllowed;
        }

        public void Record(bool good)
        {
            if (Over)
                return;

            if (good)
            {
                Streak++;
                if (!Won)
                    CupIndex++;
                return;
            }

            Misses++;
            Streak = 0;
            CupIndex = 0;
        }
    }
}
