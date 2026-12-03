using System.Collections;
using System.Linq;
using Leaving.Dialogue;
using Leaving.Player;
using Leaving.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>Talking to a neighbour turns them to face the narrator and plays their Talk state; afterwards they settle.</summary>
    public class SpeakerTests
    {
        [UnityTest]
        public IEnumerator Neighbour_FacesTheNarrator_AndTalks_ThenSettles()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Chapter1.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(0.3f);
            var runner = Object.FindAnyObjectByType<DialogueRunner>();
            var bridge = Object.FindAnyObjectByType<DialogueBridge>();
            Speaker brock = Object.FindObjectsByType<Speaker>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.name == "Brock");
            Assert.IsNotNull(brock, "Mr Brock is on the street at the start of the chapter.");
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            Transform rig = brock.transform.Find("Rig");
            float restSign = Mathf.Sign(rig.localScale.x);

            // Stand on his left, so facing the narrator means facing left.
            player.Teleport(new Vector3(brock.transform.position.x - 1.2f, player.transform.position.y, 0f));
            var interactable = brock.GetComponent<Interactable>();
            interactable.Interact();
            bridge.StartNode(interactable.YarnNode);
            yield return new WaitForSeconds(0.6f);

            Assert.IsTrue(brock.IsTalking, "Mr Brock is not talking during his conversation.");
            Assert.Less(rig.localScale.x, 0f, "Mr Brock did not turn to the narrator.");
            // His lines are acted (<<act Brock shake>> and so on): while a gesture plays he is acting it, and once it
            // is over he goes back to his Talk loop for the rest of the line.
            Animator animator = rig.GetComponent<Animator>();
            var actor = brock.GetComponent<Actor>();
            Assert.IsNotNull(actor, "Mr Brock can't be directed by the dialogue.");
            float acted = Time.realtimeSinceStartup + 5f;
            while (actor.Busy && Time.realtimeSinceStartup < acted)
                yield return null;
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Talk") || animator.GetNextAnimatorStateInfo(0).IsName("Talk"),
                "Mr Brock is not playing his Talk state once his gesture is over.");

            float deadline = Time.realtimeSinceStartup + 20f;
            while (runner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
            {
                runner.RequestNextLine();
                yield return null;
            }
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(brock.IsTalking, "Mr Brock is still talking after the conversation.");
            Assert.AreEqual(restSign, Mathf.Sign(rig.localScale.x), "Mr Brock did not turn back.");
        }
    }
}
