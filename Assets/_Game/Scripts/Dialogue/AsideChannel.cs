using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

namespace Leaving.Dialogue
{
    /// <summary>
    /// Owns the second Yarn runner that speaks asides: short lines during a minigame that never pause play.
    /// A node tagged <c>aside</c> is chatter and is dropped if another aside is playing; one also tagged <c>must</c>
    /// waits its turn instead.
    /// </summary>
    public class AsideChannel : MonoBehaviour
    {
        const string MustTag = "must";

        [Tooltip("A runner of its own, sharing the main runner's variable storage, with an AsidePresenter.")]
        [SerializeField] DialogueRunner runner;

        readonly Queue<string> queue = new Queue<string>();
        bool busy;

        public bool IsPlaying => busy;
        public int QueuedCount => queue.Count;

        void OnEnable() => runner.onDialogueComplete.AddListener(HandleComplete);
        void OnDisable() => runner.onDialogueComplete.RemoveListener(HandleComplete);

        /// <summary>Speaks the node as an aside. A node that does not exist is ignored.</summary>
        public void Say(string node)
        {
            if (string.IsNullOrEmpty(node) || runner == null || runner.YarnProject == null)
                return;
            if (!busy)
                runner.Dialogue.SetProgram(runner.YarnProject.Program);
            if (!runner.Dialogue.NodeExists(node))
                return;

            if (busy)
            {
                if (HasTag(node, MustTag))
                    queue.Enqueue(node);
                return;
            }
            Play(node);
        }

        // Yarn Spinner 3 keeps a node's tags in its "tags" header, separated by spaces.
        bool HasTag(string node, string tag)
        {
            string tags = runner.Dialogue.GetHeaderValue(node, "tags");
            return tags != null && System.Array.IndexOf(tags.Split(' ', System.StringSplitOptions.RemoveEmptyEntries), tag) >= 0;
        }

        /// <summary>Drops everything queued and stops the aside that is playing.</summary>
        public void Clear()
        {
            queue.Clear();
            if (runner != null && runner.IsDialogueRunning)
                runner.Stop().Forget();
            else
                busy = false;
        }

        void Play(string node)
        {
            busy = true;
            runner.StartDialogue(node).Forget();
        }

        void HandleComplete()
        {
            if (queue.Count > 0)
                StartCoroutine(PlayNextFrame(queue.Dequeue()));
            else
                busy = false;
        }

        System.Collections.IEnumerator PlayNextFrame(string node)
        {
            yield return null;
            Play(node);
        }
    }
}
