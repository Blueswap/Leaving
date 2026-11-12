using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.MapTracing
{
    /// <summary>
    /// Tunable numbers and the route for one version of map-tracing. Positions and distances are in map units:
    /// the sheet is 1200 by 800 with its origin at the bottom left.
    /// </summary>
    [CreateAssetMenu(menuName = "Leaving/Minigames/Map Tracing Config", fileName = "MapTracing_Ch")]
    public class MapTracingConfig : MinigameConfig
    {
        public const float SheetWidth = 1200f;
        public const float SheetHeight = 800f;

        [Tooltip("How far from the guide a drawn point still counts as on it.")]
        [Min(1f)] public float tolerance = 30f;
        [Min(1f)] public float timeLimit = 45f;
        [Range(0f, 1f)] public float accuracyToWin = 0.7f;
        [Tooltip("Map units per second when moved with keys or a stick.")]
        [Min(1f)] public float penSpeed = 320f;
        [Tooltip("Distance between scored points along the drawn line.")]
        [Min(0.5f)] public float sampleSpacing = 6f;
        public bool guideVisible = true;
        [Tooltip("Off for the epilogue: finishing always ends it and time is ignored.")]
        public bool hasLossState = true;
        [Range(0f, 1f)] public float mapFadeAmount;
        [Tooltip("Waypoints from start to finish. The guide runs through them.")]
        public List<Vector2> route = new List<Vector2>();

        /// <summary>A new config with Chapter 3's route, from the bus stop to the park's tree.</summary>
        public static MapTracingConfig CreateChapter3()
        {
            var config = CreateInstance<MapTracingConfig>();
            config.route = new List<Vector2>
            {
                new Vector2(150f, 640f),   // bus stop
                new Vector2(400f, 590f),   // mailbox
                new Vector2(680f, 500f),   // gate
                new Vector2(880f, 370f),   // park entrance
                new Vector2(1040f, 210f)   // tree
            };
            return config;
        }

        /// <summary>
        /// The epilogue's numbers: the same route, traced from memory on a faded map, with no guide, no clock and
        /// no loss. Accuracy only chooses which closing lines play.
        /// </summary>
        public static MapTracingConfig CreateEpilogue()
        {
            MapTracingConfig config = CreateChapter3();
            config.guideVisible = false;
            config.hasLossState = false;
            config.timeLimit = 600f;
            config.mapFadeAmount = 0.55f;
            config.tolerance = 40f;
            return config;
        }
    }
}
