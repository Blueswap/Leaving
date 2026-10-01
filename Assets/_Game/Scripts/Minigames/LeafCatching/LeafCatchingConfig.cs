using UnityEngine;

namespace Leaving.Minigames.LeafCatching
{
    [CreateAssetMenu(menuName = "Leaving/Minigames/Leaf Catching Config", fileName = "LeafCatching_Ch")]
    public class LeafCatchingConfig : MinigameConfig
    {
        [Min(0.05f)] public float spawnInterval = 0.9f;
        [Min(0.1f)] public float fallSpeed = 1.6f;
        [Tooltip("Sideways push in units per second. Positive blows right.")]
        public float windStrength = 0f;
        [Min(1)] public int targetCount = 10;
        [Min(1f)] public float timeLimit = 60f;
        public bool companionCalloutsEnabled = true;

        [Header("Sway")]
        public float swayAmplitude = 0.5f;
        public float swayFrequency = 2f;
    }
}
