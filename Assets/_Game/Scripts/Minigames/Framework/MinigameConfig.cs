using UnityEngine;

namespace Leaving.Minigames
{
    /// <summary>
    /// Tunable numbers for one chapter's version of a minigame.
    /// </summary>
    public abstract class MinigameConfig : ScriptableObject
    {
        [Tooltip("Yarn node prefix for this minigame's talk lines, such as Ch2_Stones.")]
        public string talkPrefix;
    }
}
