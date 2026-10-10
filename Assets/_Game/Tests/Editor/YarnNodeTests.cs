using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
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

        /// <summary>
        /// A misspelt jump is an error in the middle of a conversation, and a misspelt visited() is a topic
        /// that never appears. Neither is caught when the Yarn project compiles.
        /// </summary>
        [Test]
        public void JumpsAndVisitedChecks_NameExistingYarnNodes()
        {
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
            Assert.IsNotNull(project, "Yarn project not found.");
            var nodes = new HashSet<string>(project.NodeNames);
            var reference = new Regex(@"<<jump\s+(\w+)\s*>>|visited(?:_count)?\(""(\w+)""\)");

            string[] files = Directory.GetFiles("Assets/_Game/Dialogue", "*.yarn");
            Assert.IsNotEmpty(files);
            int checkedCount = 0;
            foreach (string file in files)
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    foreach (Match match in reference.Matches(lines[i]))
                    {
                        string node = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
                        Assert.IsTrue(nodes.Contains(node), $"{Path.GetFileName(file)} line {i + 1} refers to the Yarn node '{node}', which does not exist.");
                        checkedCount++;
                    }
                }
            }
            Assert.Greater(checkedCount, 0, "No jumps or visited checks were found; the pattern no longer matches the files.");
        }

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
