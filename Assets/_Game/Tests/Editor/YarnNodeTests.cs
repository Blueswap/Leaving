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
        [TestCase("Assets/_Game/Scenes/Chapter4.unity")]
        [TestCase("Assets/_Game/Scenes/Chapter5.unity")]
        [TestCase("Assets/_Game/Scenes/Epilogue.unity")]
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

        [TestCase("Assets/_Game/Scenes/Prologue.unity")]
        [TestCase("Assets/_Game/Scenes/Epilogue.unity")]
        public void OpeningDialogue_NamesAnExistingNode(string scenePath)
        {
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
            var nodes = new HashSet<string>(project.NodeNames);
            Scene scene = SceneTestUtility.Open(scenePath);
            List<Leaving.Dialogue.OpeningDialogue> openings = SceneTestUtility.Find<Leaving.Dialogue.OpeningDialogue>(scene);
            Assert.AreEqual(1, openings.Count, "The scene opens on exactly one conversation.");
            Assert.IsTrue(nodes.Contains(openings[0].Node), $"The opening runs '{openings[0].Node}', which does not exist.");
        }

        /// <summary>
        /// Every chapter's bed sleeps only once the chapter is finished, and nothing else sleeps.
        /// </summary>
        [Test]
        public void Sleep_IsOnlyInBedNodes_AfterTheFinishedCheck()
        {
            var node = new Regex(@"^title:\s*(\w+)\s*$", RegexOptions.Multiline);
            int beds = 0;
            foreach (string file in Directory.GetFiles("Assets/_Game/Dialogue", "Chapter*.yarn"))
            {
                string text = File.ReadAllText(file);
                MatchCollection titles = node.Matches(text);
                for (int i = 0; i < titles.Count; i++)
                {
                    string name = titles[i].Groups[1].Value;
                    int start = titles[i].Index;
                    int end = i + 1 < titles.Count ? titles[i + 1].Index : text.Length;
                    string body = text.Substring(start, end - start);
                    bool isBed = name.EndsWith("_Bed");

                    if (!isBed)
                    {
                        StringAssert.DoesNotContain("<<sleep>>", body, $"{Path.GetFileName(file)}: {name} sleeps, but only beds may.");
                        continue;
                    }

                    beds++;
                    int check = body.IndexOf("<<if not $chapter_finished>>", System.StringComparison.Ordinal);
                    int otherwise = body.IndexOf("<<else>>", System.StringComparison.Ordinal);
                    int sleep = body.IndexOf("<<sleep>>", System.StringComparison.Ordinal);
                    Assert.GreaterOrEqual(check, 0, $"{name} does not check $chapter_finished.");
                    Assert.Greater(otherwise, check, $"{name} has no branch for a finished chapter.");
                    Assert.Greater(sleep, otherwise, $"{name} does not sleep in the finished branch.");
                }
            }
            Assert.AreEqual(5, beds, "Each of the five chapters has one bed node.");
        }

        /// <summary>An aside plays during a minigame with no way to answer it, so it can never offer a choice.</summary>
        [Test]
        public void AsideNodes_HaveNoChoices()
        {
            int asides = 0;
            foreach (string file in Directory.GetFiles("Assets/_Game/Dialogue", "*.yarn"))
            {
                string[] lines = File.ReadAllLines(file);
                bool isAside = false, inBody = false;
                string title = "";
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line == "---")
                        inBody = true;
                    else if (line == "===")
                    {
                        inBody = false;
                        isAside = false;
                    }
                    else if (!inBody && line.StartsWith("title:"))
                        title = line.Substring(6).Trim();
                    else if (!inBody && line.StartsWith("tags:"))
                    {
                        isAside = System.Array.IndexOf(line.Substring(5).Split(' ', System.StringSplitOptions.RemoveEmptyEntries), "aside") >= 0;
                        if (isAside)
                            asides++;
                    }
                    else if (inBody && isAside)
                        Assert.IsFalse(line.StartsWith("->"), $"{Path.GetFileName(file)} line {i + 1}: the aside '{title}' has a choice.");
                }
            }
            Assert.Greater(asides, 0, "No aside nodes (tags: aside) were found.");
        }
    }
}
