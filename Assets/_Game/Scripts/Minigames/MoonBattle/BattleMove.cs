using System;

namespace Leaving.Minigames.MoonBattle
{
    /// <summary>One move in the pretend moon battle.</summary>
    [Serializable]
    public class BattleMove
    {
        public string id;
        public string label;
        [UnityEngine.Tooltip("The phase this move is strongest under.")]
        public MoonPhase suits;
        [UnityEngine.Tooltip("Skips the roll and always hits for 1. The opponent can't cancel it.")]
        public bool bendsRules;

        public BattleMove() { }

        public BattleMove(string id, string label, MoonPhase suits, bool bendsRules = false)
        {
            this.id = id;
            this.label = label;
            this.suits = suits;
            this.bendsRules = bendsRules;
        }
    }
}
