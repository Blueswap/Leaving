using UnityEngine;

namespace Leaving.Player
{
    /// <summary>
    /// Picks the Animator state that matches what the player is doing.
    /// The controller only needs states named Idle, Walk, Jump and Fall; no transitions or parameters.
    /// </summary>
    public class PlayerAnimation : MonoBehaviour
    {
        [SerializeField] PlayerMovement movement;
        [SerializeField] Animator animator;
        [SerializeField] float walkThreshold = 0.1f;
        [Tooltip("Optional. While the narrator acts a moment in a conversation, this leaves the animation alone.")]
        [SerializeField] Actor actor;

        static readonly int Idle = Animator.StringToHash("Idle");
        static readonly int Walk = Animator.StringToHash("Walk");
        static readonly int Jump = Animator.StringToHash("Jump");
        static readonly int Fall = Animator.StringToHash("Fall");

        int current;

        void Update()
        {
            if (actor != null && actor.Busy)
            {
                // Picked up again from scratch once the gesture or pose is over.
                current = 0;
                return;
            }

            int next;
            if (!movement.IsGrounded)
                next = movement.VerticalVelocity > 0f ? Jump : Fall;
            else
                next = Mathf.Abs(movement.Velocity) > walkThreshold ? Walk : Idle;

            if (next == current)
                return;

            // Blend rather than cut, so the body carries its weight from one motion into the next: a gentle blend
            // between standing and walking, a quick one into the air and back down.
            float blend = next == Jump || next == Fall || current == Fall ? 0.06f : 0.14f;
            current = next;
            animator.CrossFade(next, blend);
        }
    }
}
