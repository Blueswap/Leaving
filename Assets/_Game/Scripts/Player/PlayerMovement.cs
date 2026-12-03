using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Player
{
    /// <summary>
    /// Side-on walking and jumping for a 2D sprite in a 3D scene.
    /// Moves along X, follows the ground while grounded, and arcs under gravity while airborne.
    /// </summary>
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] SpriteRenderer sprite;
        [Tooltip("A cut-out character rig, turned by mirroring its scale. Used instead of the sprite when set.")]
        [SerializeField] Transform rig;
        [Tooltip("Optional. Kept on the side the player is facing.")]
        [SerializeField] Transform forwardAnchor;

        [Header("Walk")]
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float accelerationTime = 0.15f;
        [SerializeField] float decelerationTime = 0.1f;

        [Header("Jump")]
        [SerializeField] float jumpHeight = 1.4f;
        [SerializeField] float timeToApex = 0.36f;
        [Tooltip("Extra gravity while falling, for a snappier descent.")]
        [SerializeField] float fallGravityMultiplier = 1.6f;
        [Tooltip("Extra gravity while rising with the jump button released, for short hops.")]
        [SerializeField] float lowJumpGravityMultiplier = 2.5f;
        [Tooltip("How long after leaving the ground a jump is still accepted.")]
        [SerializeField] float coyoteTime = 0.1f;
        [Tooltip("How long before landing a jump press is remembered.")]
        [SerializeField] float jumpBufferTime = 0.12f;

        [Header("Bounds")]
        [SerializeField] float minX = -14f;
        [SerializeField] float maxX = 14f;
        [SerializeField] LayerMask groundMask = ~0;

        InputAction move;
        InputAction jump;
        float velocity;
        float verticalVelocity;
        float timeSinceGrounded;
        float timeSinceJumpPressed = float.MaxValue;

        public bool MovementEnabled { get; set; } = true;
        public int Facing { get; private set; } = 1;
        public float Velocity => velocity;
        public float VerticalVelocity => verticalVelocity;
        public bool IsGrounded { get; private set; } = true;

        void Awake()
        {
            move = actions.FindAction("Player/Move", true);
            jump = actions.FindAction("Player/Jump", true);
        }

        void OnEnable()
        {
            move.Enable();
            jump.Enable();
        }

        void Start()
        {
            if (TryGetGroundHeight(out float groundY))
                SetHeight(groundY);
        }

        /// <summary>Sets how far left and right the player can walk.</summary>
        public void SetBounds(float min, float max)
        {
            minX = min;
            maxX = max;
        }

        /// <summary>Moves the player in one step, at rest and standing on whatever ground is there.</summary>
        public void Teleport(Vector3 position)
        {
            transform.position = position;
            velocity = 0f;
            verticalVelocity = 0f;
            IsGrounded = true;
            if (TryGetGroundHeight(out float groundY))
                SetHeight(groundY);
        }

        /// <summary>Turns the player to face right (1) or left (-1) without moving.</summary>
        public void Face(int direction) => SetFacing(direction >= 0 ? 1 : -1);

        void Update()
        {
            float deltaTime = Time.deltaTime;
            float input = MovementEnabled ? Mathf.Clamp(move.ReadValue<Vector2>().x, -1f, 1f) : 0f;

            UpdateHorizontal(input, deltaTime);
            UpdateVertical(deltaTime);

            if (Mathf.Abs(input) > 0.01f)
                SetFacing(input > 0f ? 1 : -1);
        }

        void UpdateHorizontal(float input, float deltaTime)
        {
            float target = input * walkSpeed;
            bool speedingUp = Mathf.Abs(target) > Mathf.Abs(velocity);
            float rampTime = Mathf.Max(0.01f, speedingUp ? accelerationTime : decelerationTime);
            velocity = Mathf.MoveTowards(velocity, target, walkSpeed / rampTime * deltaTime);

            Vector3 position = transform.position;
            position.x = Mathf.Clamp(position.x + velocity * deltaTime, minX, maxX);
            transform.position = position;
        }

        void UpdateVertical(float deltaTime)
        {
            timeSinceGrounded = IsGrounded ? 0f : timeSinceGrounded + deltaTime;
            timeSinceJumpPressed = MovementEnabled && jump.WasPressedThisFrame() ? 0f : timeSinceJumpPressed + deltaTime;

            // Gravity and launch speed follow from the height and time a jump should take.
            float gravity = 2f * jumpHeight / (timeToApex * timeToApex);

            if (timeSinceJumpPressed <= jumpBufferTime && timeSinceGrounded <= coyoteTime)
            {
                verticalVelocity = gravity * timeToApex;
                IsGrounded = false;
                timeSinceJumpPressed = float.MaxValue;
                timeSinceGrounded = float.MaxValue;
            }

            bool hasGround = TryGetGroundHeight(out float groundY);
            if (IsGrounded)
            {
                if (hasGround)
                    SetHeight(groundY);
                return;
            }

            float multiplier = 1f;
            if (verticalVelocity < 0f)
                multiplier = fallGravityMultiplier;
            else if (!jump.IsPressed())
                multiplier = lowJumpGravityMultiplier;

            verticalVelocity -= gravity * multiplier * deltaTime;
            float height = transform.position.y + verticalVelocity * deltaTime;

            if (hasGround && verticalVelocity <= 0f && height <= groundY)
            {
                height = groundY;
                verticalVelocity = 0f;
                IsGrounded = true;
            }
            SetHeight(height);
        }

        /// <summary>Turns to face right (positive) or left (negative) without moving; used when a scene directs the narrator.</summary>
        public void FaceToward(int side) => SetFacing(side >= 0 ? 1 : -1);

        void SetFacing(int facing)
        {
            if (facing == Facing)
                return;

            Facing = facing;
            if (rig != null)
            {
                Vector3 scale = rig.localScale;
                scale.x = Mathf.Abs(scale.x) * facing;
                rig.localScale = scale;
            }
            else if (sprite != null)
                sprite.flipX = facing < 0;

            if (forwardAnchor != null)
            {
                Vector3 local = forwardAnchor.localPosition;
                local.x = Mathf.Abs(local.x) * facing;
                forwardAnchor.localPosition = local;
            }
        }

        void SetHeight(float height)
        {
            Vector3 position = transform.position;
            position.y = height;
            transform.position = position;
        }

        bool TryGetGroundHeight(out float height)
        {
            Vector3 origin = transform.position + Vector3.up * 10f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 50f, groundMask, QueryTriggerInteraction.Ignore))
            {
                height = hit.point.y;
                return true;
            }
            height = 0f;
            return false;
        }
    }
}
