using System;
using System.Collections.Generic;
using Leaving.Dialogue;
using UnityEngine;

namespace Leaving.Player
{
    /// <summary>
    /// A character the dialogue can direct. Conversations used to play one Talk loop whatever was said; an actor
    /// can be told to act a moment (a nod, a sigh, a wave, a hug), to hold a pose (sad, listening, looking down)
    /// and to turn toward or away from someone. Yarn finds actors by name (Me, Someone, Pell, Brock, Pip) through
    /// ActingCommands.
    /// <para>While an actor acts or holds a pose, the scripts that normally pick its animation (PlayerAnimation,
    /// Speaker) leave it alone, and pick it up again when it is released. Held poses and turns clear by themselves
    /// once no conversation is running, so a scene never leaves a character stuck looking at the floor.</para>
    /// </summary>
    public class Actor : MonoBehaviour
    {
        static readonly List<Actor> Active = new List<Actor>();

        [Tooltip("The name Yarn uses for this character: Me, Someone, Pell, Brock, Pip.")]
        [SerializeField] string actorName;
        [SerializeField] Animator animator;
        [Tooltip("The rig root; its X scale sets which way the character faces. Unused when movement is set.")]
        [SerializeField] Transform rig;
        [Tooltip("Set on the player: facing goes through movement.")]
        [SerializeField] PlayerMovement movement;

        bool acting;
        float actingUntil;
        int pose;
        float quietFor;
        DialogueBridge dialogue;

        public string Name => actorName;
        /// <summary>Acting a gesture or holding a pose: the usual animation scripts keep their hands off.</summary>
        public bool Busy => acting || pose != 0;
        public bool TurnedAway { get; private set; }
        /// <summary>A point in world X this actor has been told to face, or null to face as usual.</summary>
        public float? FaceX { get; private set; }
        public PlayerMovement Movement => movement;

        /// <summary>Raised when the actor stops acting and holds no pose; whoever animates it normally takes over.</summary>
        public event Action Released;

        void OnEnable() => Active.Add(this);
        void OnDisable()
        {
            Active.Remove(this);
            acting = false;
            pose = 0;
            TurnedAway = false;
            FaceX = null;
        }

        /// <summary>The active actor with this name (the one in the current area), or null.</summary>
        public static Actor Find(string name)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null && Active[i].isActiveAndEnabled && string.Equals(Active[i].actorName, name, StringComparison.OrdinalIgnoreCase))
                    return Active[i];
            return null;
        }

        /// <summary>Plays a gesture once (state Act_{gesture}), then returns to the held pose or to its usual animation.</summary>
        public float Act(string gesture)
        {
            int state = Animator.StringToHash("Act_" + gesture);
            if (animator == null || !animator.HasState(0, state))
            {
                Debug.LogWarning($"{actorName} has no gesture '{gesture}'.", this);
                return 0f;
            }
            float length = ClipLength("Act_" + gesture);
            animator.CrossFade(state, 0.16f);
            acting = true;
            actingUntil = Time.time + length;
            return length;
        }

        /// <summary>Holds a looping pose (state Pose_{name}) until told otherwise; "none" lets go.</summary>
        public void Pose(string name)
        {
            if (string.IsNullOrEmpty(name) || name == "none")
            {
                bool held = pose != 0;
                pose = 0;
                if (held && !acting)
                    Released?.Invoke();
                return;
            }
            int state = Animator.StringToHash("Pose_" + name);
            if (animator == null || !animator.HasState(0, state))
            {
                Debug.LogWarning($"{actorName} has no pose '{name}'.", this);
                return;
            }
            pose = state;
            if (!acting)
                animator.CrossFade(state, 0.3f);
        }

        /// <summary>Plays an animator state directly for a while (used for walking into a hug).</summary>
        public void Hold(string state, float seconds)
        {
            int hash = Animator.StringToHash(state);
            if (animator == null || !animator.HasState(0, hash))
                return;
            animator.CrossFade(hash, 0.1f);
            acting = true;
            actingUntil = Time.time + seconds;
        }

        public void TurnAway(bool away) => TurnedAway = away;

        /// <summary>Faces a point in world X (another character), or stops when given null.</summary>
        public void Face(float? x)
        {
            FaceX = x;
            if (x == null)
                return;
            int side = x.Value >= transform.position.x ? 1 : -1;
            if (movement != null)
                movement.FaceToward(side);
            else if (rig != null && GetComponent<Speaker>() == null)
            {
                Vector3 scale = rig.localScale;
                scale.x = Mathf.Abs(scale.x) * side;
                rig.localScale = scale;
            }
        }

        /// <summary>Lets go of everything a scene asked for.</summary>
        public void ResetActing()
        {
            bool held = pose != 0;
            pose = 0;
            TurnedAway = false;
            FaceX = null;
            if (held && !acting)
                Released?.Invoke();
        }

        void Update()
        {
            if (acting && Time.time >= actingUntil)
            {
                acting = false;
                if (pose != 0)
                    animator.CrossFade(pose, 0.3f);
                else
                    Released?.Invoke();
            }

            if (pose != 0 || TurnedAway || FaceX != null)
            {
                if (dialogue == null)
                    dialogue = FindAnyObjectByType<DialogueBridge>();
                bool talking = dialogue != null && dialogue.IsBusy;
                quietFor = talking ? 0f : quietFor + Time.deltaTime;
                if (quietFor > 0.4f)
                    ResetActing();
            }
        }

        float ClipLength(string state)
        {
            RuntimeAnimatorController controller = animator.runtimeAnimatorController;
            if (controller != null)
                foreach (AnimationClip clip in controller.animationClips)
                    if (clip != null && clip.name.EndsWith("_" + state, StringComparison.Ordinal))
                        return clip.length;
            return 1.5f;
        }
    }
}
