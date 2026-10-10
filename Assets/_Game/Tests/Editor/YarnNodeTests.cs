using System.Collections.Generic;
using Leaving.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace Leaving.Tests
{
    public class YarnNodeTests
    {
        const string YarnProjectPath = "Assets/_Game/Dialogue/Leaving.yarnproject";

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        [TestCase("Assets/_Game/Scenes/Chapter1.unity")]
        [TestCase("Assets/_Game/Scenes/Chapter2.unity")]
        [TestCase("Assets/_Game/Scenes/Chapter3.unity")]
        public void Interactables_NameExistingYarnNodes(string scenePath)
        {
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
            Assert.IsNotNull(project, "Yarn project not found.");
            var nodes = new HashSet<string>(project.NodeNames);

            Scene scene = SceneTestUtility.Open(scenePath);
            List<Interactable> interactables = SceneTestUtility.Find<Interactable>(scene);
            Assert.IsNotEmpty(interactables, "The scene has nothing to interact with.");

            foreach (Interactable interactable in interactables)
            {
                if (string.IsNullOrEmpty(interactable.YarnNode))
                    continue;
                Assert.IsTrue(nodes.Contains(interactable.YarnNode),
                    $"{interactable.name} runs the Yarn node '{interactable.YarnNode}', which does not exist.");
            }
        }
    }
}
