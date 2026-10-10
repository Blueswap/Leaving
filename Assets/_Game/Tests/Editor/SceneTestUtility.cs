using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Leaving.Tests
{
    /// <summary>
    /// Opens a scene beside whatever is open in the editor and closes it again afterwards.
    /// </summary>
    public static class SceneTestUtility
    {
        static Scene opened;
        static bool hasOpened;

        public static Scene Open(string path)
        {
            Assert.IsTrue(File.Exists(path), $"{path} has not been built.");
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.isLoaded)
                return scene;

            opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            hasOpened = true;
            return opened;
        }

        public static void CloseOpened()
        {
            if (hasOpened)
                EditorSceneManager.CloseScene(opened, true);
            hasOpened = false;
        }

        /// <summary>Every component of a type in the scene, inactive objects included.</summary>
        public static List<T> Find<T>(Scene scene) where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
                found.AddRange(root.GetComponentsInChildren<T>(true));
            return found;
        }
    }
}
