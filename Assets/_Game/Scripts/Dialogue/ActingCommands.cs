using System;
using Leaving.Player;
using UnityEngine;
using Yarn.Unity;

namespace Leaving.Dialogue
{
    /// <summary>
    /// Yarn commands that direct the characters during a conversation, so bodies act the lines instead of one Talk
    /// loop playing whatever is said. Characters are named Me, Someone, Pell, Brock and Pip.
    /// <code>
    /// &lt;&lt;act Someone nod&gt;&gt;          a gesture, once: nod shake laugh sigh shrug wave point reach surprised
    ///                                look_up look_down think shy excited hug
    /// &lt;&lt;pose Someone sad&gt;&gt;         a held pose until "none" or the conversation ends: sad listen look_down
    ///                                look_up think shy
    /// &lt;&lt;face Someone Me&gt;&gt;          turn toward another character
    /// &lt;&lt;turn_away Someone&gt;&gt;        turn away from the narrator; &lt;&lt;turn_back Someone&gt;&gt;
    /// &lt;&lt;hug Me Someone&gt;&gt;           step together, hold each other, step apart (waits until done)
    /// </code>
    /// A gesture plays beside the next line rather than holding it up, as people move while they speak. Unknown
    /// names are ignored, so a line still plays if its character is not in the area.
    /// </summary>
    public static class ActingCommands
    {
        public static void Register(DialogueRunner runner)
        {
            runner.AddCommandHandler("act", (Action<string, string>)Act);
            runner.AddCommandHandler("pose", (Action<string, string>)Pose);
            runner.AddCommandHandler("face", (Action<string, string>)Face);
            runner.AddCommandHandler("turn_away", (Action<string>)TurnAway);
            runner.AddCommandHandler("turn_back", (Action<string>)TurnBack);
            runner.AddCommandHandler("hug", (Func<string, string, YarnTask>)Hug);
        }

        static Actor Find(string name) => Actor.Find(name);

        static void Act(string name, string gesture) => Find(name)?.Act(gesture);

        static void Pose(string name, string pose) => Find(name)?.Pose(pose);

        static void TurnAway(string name) => Find(name)?.TurnAway(true);

        static void TurnBack(string name) => Find(name)?.TurnAway(false);

        static void Face(string name, string target)
        {
            Actor actor = Find(name), other = Find(target);
            if (actor != null && other != null)
                actor.Face(other.transform.position.x);
        }

        /// <summary>
        /// The one who can walk (the narrator, if either is) steps up to the other; both turn in, hold each other,
        /// and the walker steps back to where they stood.
        /// </summary>
        static async YarnTask Hug(string first, string second)
        {
            Actor a = Find(first), b = Find(second);
            if (a == null || b == null)
                return;
            Actor walker = a.Movement != null ? a : b.Movement != null ? b : a;
            Actor still = walker == a ? b : a;

            float from = walker.transform.position.x, toward = Mathf.Sign(still.transform.position.x - from);
            if (toward == 0f)
                toward = 1f;
            float to = still.transform.position.x - toward * 0.55f;
            walker.Face(still.transform.position.x);
            still.Face(walker.transform.position.x);

            await Slide(walker, from, to, 0.5f);
            float hold = Mathf.Max(walker.Act("hug"), still.Act("hug"));
            await Wait(hold);
            await Slide(walker, to, from, 0.45f);
            walker.Face(still.transform.position.x);
        }

        static async YarnTask Slide(Actor walker, float from, float to, float seconds)
        {
            if (Mathf.Abs(to - from) < 0.05f)
                return;
            walker.Hold("Walk", seconds);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (walker == null)
                    return;
                Vector3 position = walker.transform.position;
                position.x = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                walker.transform.position = position;
                await YarnTask.Yield();
            }
            if (walker == null)
                return;
            Vector3 end = walker.transform.position;
            end.x = to;
            walker.transform.position = end;
        }

        static async YarnTask Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
                await YarnTask.Yield();
        }
    }
}
