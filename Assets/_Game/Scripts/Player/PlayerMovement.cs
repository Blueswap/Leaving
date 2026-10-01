using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Player
{
    /// <summary>
    /// Side-on walking for a 2D sprite in a 3D scene. Moves along X and follows the ground.
    /// </summary>
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] SpriteRenderer sprite;
        [Tooltip("Optional. Kept on the side the player is facing.")]
        [SerializeField] Transform forwardAnchor;

        [Header("Feel")]
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float accelerationTime = 0.15f;
        [SerializeField] float decelerationTime = 0.1f;

        [Header("Bounds")]
        [SerializeField] float minX = -14f;
        [SerializeField] float maxX = 14f;
        [SerializeField] LayerMask groundMask = ~0;

        InputAction move;
        float velocity;

        public bool MovementEnabled { get; set; } = true;
        public int Facing { get; private set; } = 1;
        public float Velocity => velocity;

        void Awake()
        {
            move = actions.FindAction("Player/Move", true);
        }

        void OnEnable()
        {
            move.Enable();
        }

        void Start()
        {
            SnapToGround();
        }

        void Update()
        {
            float input = MovementEnabled ? Mathf.Clamp(move.ReadValue<Vector2>().x, -1f, 1f) : 0f;
            float target = input * walkSpeed;
            bool speedingUp = Mathf.Abs(target) > Mathf.Abs(velocity);
            float rampTime = Mathf.Max(0.01f, speedingUp ? accelerationTime : decelerationTime);
            velocity = Mathf.MoveTowards(velocity, target, walkSpeed / rampTime * Time.deltaTime);

            Vector3 position = transform.position;
            position.x = Mathf.Clamp(position.x + velocity * Time.deltaTime, minX, maxX);
            transform.position = position;
            SnapToGround();

            if (Mathf.Abs(input) > 0.01f)
                SetFacing(input > 0f ? 1 : -1);
        }

        void SetFacing(int facing)
        {
            if (facing == Facing)
                return;

            Facing = facing;
            if (sprite != null)
                sprite.flipX = facing < 0;

            if (forwardAnchor != null)
            {
                Vector3 local = forwardAnchor.localPosition;
                local.x = Mathf.Abs(local.x) * facing;
                forwardAnchor.localPosition = local;
            }
        }

        void SnapToGround()
        {
            Vector3 origin = transform.position + Vector3.up * 10f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 50f, groundMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 position = transform.position;
                position.y = hit.point.y;
                transform.position = position;
            }
        }
    }
}
