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
        TooStrong,
        Spilled
    }

    /// <summary>
    /// One cup: pour until full and let go, let it steep, lift the leaves. The cup is right when the leaves come out inside
    /// the steep window; left too long, it is judged too strong on its own.
    /// </summary>
    public sealed class TeaCup
    {
        readonly TeaSteepingConfig config;
        readonly float windowMin;
        readonly float windowMax;
        bool steadyArmed;

        public CupPhase Phase { get; private set; } = CupPhase.Pouring;
        public CupResult Result { get; private set; }
        /// <summary>0 when empty, 1 when full.</summary>
        public float Fill { get; private set; }
        /// <summary>Seconds of steep time since the cup was full, scaled by the config's timer scale.</summary>
        public float SteepTime { get; private set; }
        /// <summary>0 for pale water, 1 for the darkest tea.</summary>
        public float Darkness => Mathf.Clamp01(SteepTime / config.darkestAt);

        /// <summary>The middle of this cup's steep window, in steep time: the colour to aim for.</summary>
        public float WindowMid => (windowMin + windowMax) * 0.5f;

        /// <summary>True once a hoof has steadied an over-pour on this cup.</summary>
        public bool Steadied { get; private set; }

        /// <summary>A cup with the steep window of this level: the first cup's, or the second cup's when second is set.</summary>
        public TeaCup(TeaSteepingConfig config, TeaLevel level, bool second)
        {
            this.config = config;
            windowMin = second ? level.secondCupWindowMin : level.steepWindowMin;
            windowMax = second ? level.secondCupWindowMax : level.steepWindowMax;
        }

        /// <summary>Lets the next over-pour be saved, once: the hoof steadies the cup.</summary>
        public void ArmSteady()
        {
            if (!Steadied)
                steadyArmed = true;
        }

        /// <summary>Takes the armed steadying hand away again, for a pour it was not meant for.</summary>
        public void DisarmSteady() => steadyArmed = false;

        /// <summary>
        /// Pours for a stretch of time and keeps filling while held. Past the spill margin the tea spills, unless a
        /// steadying hand was armed.
        /// </summary>
        public void Pour(float seconds)
        {
            if (Phase != CupPhase.Pouring || seconds <= 0f)
                return;

            float spillAt = 1f + config.spillMargin;
            Fill = Mathf.Min(spillAt, Fill + config.pourRate * seconds);
            if (Fill < spillAt)
                return;

            if (steadyArmed && !Steadied)
            {
                steadyArmed = false;
                Steadied = true;
                Fill = 1f;
                Phase = CupPhase.Steeping;
            }
            else
                Judge(CupResult.Spilled);
        }

        /// <summary>Lets go of the kettle. A full cup starts steeping; one not yet full stays as it is.</summary>
        public void Release()
        {
            if (Phase == CupPhase.Pouring && Fill >= 1f)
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

            if (SteepTime < windowMin)
                Judge(CupResult.TooWeak);
            else if (SteepTime > windowMax)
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
