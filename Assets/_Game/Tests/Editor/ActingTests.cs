using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;

namespace Leaving.Tests
{
    /// <summary>
    /// The dialogue directs characters by name with gestures and poses (<<act Someone nod>>, <<pose Me sad>>). A typo,
    /// or a gesture a character's controller lacks, would only show as a warning in play; these checks catch it here.
    /// </summary>
    public class ActingTests
    {
        const string Animations = "Assets/_Game/Art/Animations";

        // Who each name in the dialogue is, by the folder its controller lives in.
        static readonly Dictionary<string, string> Controllers = new Dictionary<string, string>
        {
            ["Me"] = "Hare", ["Someone"] = "Deer", ["Pell"] = "Pell", ["Brock"] = "Brock", ["Pip"] = "Pip"
        };

        static IEnumerable<(string File, string Command, string Who, string What)> Cues()
        {
            var pattern = new Regex(@"<<(act|pose|turn_away|turn_back|face|hug)\s+(\w+)(?:\s+(\w+))?\s*>>");
            foreach (string file in Directory.GetFiles("Assets/_Game/Dialogue", "*.yarn"))
                foreach (Match match in pattern.Matches(File.ReadAllText(file)))
                    yield return (Path.GetFileName(file), match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value);
        }

        static HashSet<string> States(string character)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{Animations}/{character}/{character}.controller");
            Assert.IsNotNull(controller, $"No controller for {character}.");
            return new HashSet<string>(controller.layers[0].stateMachine.states.Select(s => s.state.name));
        }

        [Test]
        public void EveryActingCue_NamesACharacter()
        {
            foreach ((string file, string command, string who, string what) in Cues())
            {
                Assert.IsTrue(Controllers.ContainsKey(who), $"{file}: <<{command} {who} ...>> names nobody the dialogue can direct.");
                if (command == "face" || command == "hug")
                    Assert.IsTrue(Controllers.ContainsKey(what), $"{file}: <<{command} {who} {what}>> names nobody for the second character.");
            }
        }

        [Test]
        public void EveryGestureAndPose_ExistsForItsCharacter()
        {
            var states = Controllers.Values.Distinct().ToDictionary(c => c, States);
            foreach ((string file, string command, string who, string what) in Cues())
            {
                if (!Controllers.TryGetValue(who, out string character))
                    continue;
                if (command == "act")
                    Assert.IsTrue(states[character].Contains("Act_" + what), $"{file}: {who} has no gesture '{what}'.");
                else if (command == "pose" && what != "none")
                    Assert.IsTrue(states[character].Contains("Pose_" + what), $"{file}: {who} has no pose '{what}'.");
                else if (command == "hug")
                {
                    Assert.IsTrue(states[character].Contains("Act_hug"), $"{file}: {who} can't hug.");
                    Assert.IsTrue(states[Controllers[what]].Contains("Act_hug"), $"{file}: {what} can't hug.");
                }
            }
        }

        [Test]
        public void TheNarrator_CanWalkIntoAHug()
        {
            Assert.IsTrue(States("Hare").Contains("Walk"), "The hug walks the narrator in with the Walk state.");
        }
    }
}
