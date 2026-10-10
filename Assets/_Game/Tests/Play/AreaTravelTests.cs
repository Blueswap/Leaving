using System.Collections;
using Leaving.Player;
using Leaving.UI;
using Leaving.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Leaving.Tests
{
    /// <summary>
    /// Travel between two areas built in memory: a low one at the origin and a higher one 1000 units away.
    /// </summary>
    public class AreaTravelTests
    {
        const string InputPath = "Assets/_Game/Input/LeavingInput.inputactions";
        const float SecondGroundY = 2f;

        GameObject root;
        AreaManager manager;
        PlayerMovement player;
        Interactor interactor;
        Area first, second, third;

        [UnitySetUp]
        public IEnumerator Build()
        {
            // Inactive while it is wired, so no Awake runs with missing references.
            root = new GameObject("TravelTest");
            root.SetActive(false);

            first = MakeArea("First", 0f, -5f, 5f, 0f);
            second = MakeArea("Second", 1000f, -5f, 5f, SecondGroundY);
            third = MakeArea("Third", 2000f, -5f, 5f, 0f);

            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(root.transform);
            player = playerObject.AddComponent<PlayerMovement>();
            SetField(player, "actions", input);

            var prompt = MakePrompt();
            interactor = playerObject.AddComponent<Interactor>();
            SetField(interactor, "actions", input);
            SetField(interactor, "prompt", prompt);

            var faderObject = new GameObject("Fader", typeof(CanvasGroup));
            faderObject.transform.SetParent(root.transform);
            var fader = faderObject.AddComponent<ScreenFader>();

            manager = root.AddComponent<AreaManager>();
            SetField(manager, "areas", new[] { first, second, third });
            SetField(manager, "startArea", first);
            SetField(manager, "player", player);
            SetField(manager, "interactor", interactor);
            SetField(manager, "fader", fader);
            SetField(manager, "cameraTarget", playerObject.transform);

            root.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void Destroy() => Object.Destroy(root);

        [UnityTest]
        public IEnumerator Start_ActivatesOnlyTheStartArea()
        {
            Assert.AreSame(first, manager.Current);
            Assert.IsTrue(first.gameObject.activeSelf);
            Assert.IsFalse(second.gameObject.activeSelf);
            yield break;
        }

        [UnityTest]
        public IEnumerator Travel_MovesPlayerOntoTheTargetGround()
        {
            manager.Travel(second, 1002f);
            yield return WaitForTravel();

            Assert.AreSame(second, manager.Current);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsTrue(second.gameObject.activeSelf);
            Assert.AreEqual(1002f, player.transform.position.x, 0.01f);
            Assert.AreEqual(SecondGroundY, player.transform.position.y, 0.05f);
            Assert.IsTrue(player.IsGrounded);
            Assert.IsTrue(player.MovementEnabled);
        }

        [UnityTest]
        public IEnumerator Travel_WhileTravelling_IsIgnored()
        {
            manager.Travel(second, 1000f);
            Assert.IsTrue(manager.IsTravelling);
            Assert.IsFalse(interactor.enabled, "The interactor stays off for the whole trip.");

            // Fading out: still in the first area. A request for somewhere else must not start a second trip.
            manager.Travel(third, 2000f);

            float deadline = Time.realtimeSinceStartup + 3f;
            while (manager.Current != second && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreSame(second, manager.Current);

            // Fading in: arrived, but not finished.
            Assert.IsTrue(manager.IsTravelling);
            manager.Travel(first, 0f);
            yield return WaitForTravel();

            Assert.AreSame(second, manager.Current);
            Assert.IsFalse(third.gameObject.activeSelf);
            Assert.IsTrue(interactor.enabled);
        }

        [UnityTest]
        public IEnumerator Travel_ArrivalOutsideBounds_IsClamped()
        {
            manager.Travel(second, 5000f);
            yield return WaitForTravel();

            Assert.AreEqual(second.MaxX, player.transform.position.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator Travel_RoundTrip_ReturnsToStart()
        {
            manager.Travel(second, 1000f);
            yield return WaitForTravel();
            manager.Travel(first, 1f);
            yield return WaitForTravel();

            Assert.AreSame(first, manager.Current);
            Assert.AreEqual(1f, player.transform.position.x, 0.01f);
            Assert.AreEqual(0f, player.transform.position.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator Travel_RaisesAreaChanged()
        {
            Area reported = null;
            manager.AreaChanged += area => reported = area;
            manager.Travel(second, 1000f);
            yield return WaitForTravel();

            Assert.AreSame(second, reported);
        }

        IEnumerator WaitForTravel()
        {
            float deadline = Time.realtimeSinceStartup + 3f;
            while (manager.IsTravelling && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(manager.IsTravelling, "Travel did not finish within 3 seconds.");
            yield return null;
        }

        Area MakeArea(string name, float originX, float minX, float maxX, float groundY)
        {
            var areaObject = new GameObject(name);
            areaObject.transform.SetParent(root.transform);
            areaObject.transform.position = new Vector3(originX, 0f, 0f);

            // A box whose top face is the ground.
            var ground = new GameObject("Ground");
            ground.transform.SetParent(areaObject.transform, false);
            ground.transform.localPosition = new Vector3(0f, groundY - 0.5f, 0f);
            ground.AddComponent<BoxCollider>().size = new Vector3(40f, 1f, 4f);

            var area = areaObject.AddComponent<Area>();
            SetField(area, "displayName", name);
            SetField(area, "minX", originX + minX);
            SetField(area, "maxX", originX + maxX);
            return area;
        }

        InteractPrompt MakePrompt()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            canvas.transform.SetParent(root.transform);
            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(canvas.transform, false);
            var prompt = canvas.AddComponent<InteractPrompt>();
            SetField(prompt, "label", (RectTransform)label.transform);
            return prompt;
        }

        static void SetField(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"{target.GetType().Name} has no serialized field '{field}'.");
            switch (value)
            {
                case Object[] references:
                    property.arraySize = references.Length;
                    for (int i = 0; i < references.Length; i++)
                        property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
                    break;
                case Object reference: property.objectReferenceValue = reference; break;
                case string text: property.stringValue = text; break;
                case float number: property.floatValue = number; break;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
