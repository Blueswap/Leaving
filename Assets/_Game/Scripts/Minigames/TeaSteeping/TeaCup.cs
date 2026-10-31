using UnityEngine;

namespace Leaving.Minigames.TeaSteeping
{
    public enum CupPhase
    {
        Pouring,
        Steeping,
        Judged
    }

    public enum CupResult
    {
        None,
        JustRight,
        TooWeak,
        TooStrong
    }

    /// <summary>
    /// One cup: pour until full, let it steep, lift the leaves. The cup is right when the leaves come out inside
    /// the steep window; left too long, it is judged too strong on its own.
    /// </summary>
    public sealed class TeaCup
    {
        readonly TeaSteepingConfig config;

        public CupPhase Phase { get; private set; } = CupPhase.Pouring;
        public CupResult Result { get; private set; }
        /// <summary>0 when empty, 1 when full.</summary>
        public float Fill { get; private set; }
        /// <summary>Seconds of steep time since the cup was full, scaled by the config's timer scale.</summary>
        public float SteepTime { get; private set; }
        /// <summary>0 for pale water, 1 for the darkest tea.</summary>
        public float Darkness => Mathf.Clamp01(SteepTime / config.darkestAt);

        public TeaCup(TeaSteepingConfig config) => this.config = config;

        /// <summary>Pours for a stretch of time. The cup starts steeping the moment it is full.</summary>
        public void Pour(float seconds)
        {
            if (Phase != CupPhase.Pouring || seconds <= 0f)
                return;

            Fill = Mathf.Min(1f, Fill + config.pourRate * seconds);
            if (Fill >= 1f)
                Phase = CupPhase.Steeping;
        }

        /// <summary>Lets a full cup steep for a stretch of real time.</summary>
        public void Steep(float seconds)
        {
            if (Phase != CupPhase.Steeping || seconds <= 0f)
                return;

            SteepTime += seconds * config.timerScale;
            if (SteepTime >= config.overSteepTime)
                Judge(CupResult.TooStrong);
        }

        /// <summary>Takes the leaves out and judges the cup. Ignored unless it is steeping.</summary>
        public void Lift()
        {
            if (Phase != CupPhase.Steeping)
                return;

            if (SteepTime < config.steepWindowMin)
                Judge(CupResult.TooWeak);
            else if (SteepTime > config.steepWindowMax)
                Judge(CupResult.TooStrong);
            else
                Judge(CupResult.JustRight);
        }

        void Judge(CupResult result)
        {
            Result = result;
            Phase = CupPhase.Judged;
        }

        /// <summary>
        /// The tea's colour for a darkness, pulled towards the middle of the range as the colour cue weakens.
        /// </summary>
        public static Color Tint(float darkness, float cueStrength, Color pale, Color dark)
        {
            Color middle = Color.Lerp(pale, dark, 0.5f);
            return Color.Lerp(middle, Color.Lerp(pale, dark, darkness), cueStrength);
        }
    }
}
