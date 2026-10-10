using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Leaving.Player
{
    /// <summary>
    /// Something the player can walk up to and interact with.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [SerializeField] string prompt = "Talk";
        [Tooltip("Yarn node to run on interact. Leave empty to only raise the event.")]
        [SerializeField] string yarnNode;
        [SerializeField] float radius = 1.2f;
        [SerializeField] Vector3 promptOffset = new Vector3(0f, 2.2f, 0f);
        [SerializeField] UnityEvent onInteract;

        static readonly List<Interactable> all = new List<Interactable>();

        public static IReadOnlyList<Interactable> All => all;
        public string Prompt => prompt;
        public string YarnNode => yarnNode;
        public float Radius => radius;
        public Vector3 PromptPosition => transform.position + promptOffset;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Raised on interact, for scripts that subscribe from code.</summary>
        public event Action Interacted;

        public void Interact()
        {
            onInteract?.Invoke();
            Interacted?.Invoke();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
