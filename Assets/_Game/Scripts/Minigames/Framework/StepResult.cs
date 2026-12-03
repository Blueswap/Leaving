namespace Leaving.Minigames
{
    /// <summary>How one step of a stepped minigame went.</summary>
    public enum StepResult { Great, Ok, Fail }

    public static class StepResults
    {
        /// <summary>The name Yarn sees in $step_result.</summary>
        public static string StepResultName(StepResult r)
        {
            switch (r)
            {
                case StepResult.Great: return "great";
                case StepResult.Ok: return "ok";
                default: return "fail";
            }
        }
    }
}
