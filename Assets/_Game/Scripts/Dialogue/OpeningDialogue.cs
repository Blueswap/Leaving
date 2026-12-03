using System.Collections;
using Leaving.Core;
using UnityEngine;

namespace Leaving.Dialogue
{
    /// <summary>Starts a conversation by itself once the scene has faded in, for scenes that open on words.</summary>
    public class OpeningDialogue : MonoBehaviour
    {
        [SerializeField] DialogueBridge bridge;
        [SerializeField] string node;
        [Tooltip("Seconds after the scene opens. Long enough for the fade in.")]
        [SerializeField] float delay = 1.6f;

        public string Node => node;

        IEnumerator Start()
        {
            // A bridging monologue over black comes first.
            yield return null;
            var transition = FindFirstObjectByType<ChapterTransition>();
            while (transition != null && transition.IsBridging)
                yield return null;
            yield return new WaitForSeconds(delay);
            bridge.StartNode(node);
        }
    }
}
