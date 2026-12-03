using Leaving.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>Wiring for PlayMode tests that build their objects in memory.</summary>
    public static class PlayTestUtility
    {
        public static void SetField(Object target, string field, object value)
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
                case bool flag: property.boolValue = flag; break;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The conversation's runner; the aside runner next to it is not the one tests drive.</summary>
        public static Yarn.Unity.DialogueRunner MainRunner()
        {
            foreach (Yarn.Unity.DialogueRunner runner in Object.FindObjectsByType<Yarn.Unity.DialogueRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (runner.GetComponent<Leaving.Dialogue.AsideChannel>() == null)
                    return runner;
            return null;
        }

        /// <summary>The smallest prompt the Interactor accepts: a canvas with an empty label.</summary>
        public static InteractPrompt MakePrompt(Transform parent)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            canvas.transform.SetParent(parent);
            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(canvas.transform, false);
            var prompt = canvas.AddComponent<InteractPrompt>();
            SetField(prompt, "label", (RectTransform)label.transform);
            return prompt;
        }
    }
}
