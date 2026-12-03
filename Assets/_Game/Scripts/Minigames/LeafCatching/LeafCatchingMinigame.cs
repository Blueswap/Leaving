using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Minigames.LeafCatching
{
    /// <summary>
    /// Catch the target number of leaves before the timer runs out.
    /// </summary>
    public class LeafCatchingMinigame : MinigameBase<LeafCatchingConfig>
    {
        [SerializeField] LeafSpawner spawner;
        [Tooltip("Trigger volume in front of the player. A leaf inside it can be caught.")]
        [SerializeField] BoxCollider catchZone;
        [SerializeField] InputActionAsset actions;
        [SerializeField, Range(0f, 1f)] float calloutChance = 0.4f;

        InputAction interact;
        bool halfwayTalked;

        public int Caught { get; private set; }
        public int Target => Config != null ? Config.targetCount : 0;
        public float TimeRemaining { get; private set; }

        void Awake()
        {
            interact = actions.FindAction("Player/Interact", true);
        }

        void OnEnable()
        {
            interact.Enable();
            spawner.OnSpawned += HandleSpawned;
        }

        void OnDisable()
        {
            spawner.OnSpawned -= HandleSpawned;
        }

        protected override void OnBegin()
        {
            Caught = 0;
            halfwayTalked = false;
            TimeRemaining = Config.timeLimit;
            spawner.StartSpawning(Config);
        }

        protected override void OnEnd(bool won)
        {
            spawner.StopSpawning();
        }

        void Update()
        {
            if (State != MinigameState.Active)
                return;

            if (interact.WasPressedThisFrame() && TryCatch())
            {
                Caught++;
                if (Caught >= Config.targetCount)
                {
                    Finish(true);
                    return;
                }
                if (Caught % 3 == 0)
                    Talk("caught");
            }

            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            if (!halfwayTalked && TimeRemaining > 0f && TimeRemaining <= Config.timeLimit * 0.5f)
            {
                halfwayTalked = true;
                Talk("halfway");
            }
            if (TimeRemaining <= 0f)
                Finish(false);
        }

        bool TryCatch()
        {
            // Depth is ignored: leaves and the player share one plane.
            Bounds zone = catchZone.bounds;
            for (int i = spawner.Active.Count - 1; i >= 0; i--)
            {
                LeafMotion leaf = spawner.Active[i];
                Vector3 position = leaf.transform.position;
                if (position.x < zone.min.x || position.x > zone.max.x ||
                    position.y < zone.min.y || position.y > zone.max.y)
                    continue;

                spawner.Release(leaf);
                return true;
            }
            return false;
        }

        void HandleSpawned(LeafMotion leaf)
        {
            if (State != MinigameState.Active || !Config.companionCalloutsEnabled)
                return;
            if (UnityEngine.Random.value > calloutChance)
                return;

            bool left = leaf.transform.position.x < catchZone.bounds.center.x;
            Talk(left ? "left" : "right");
        }
    }
}
