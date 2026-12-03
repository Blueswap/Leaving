using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The characters' acting: gestures played once (Act_nod, Act_wave, Act_hug ...) and poses held while a line
    /// lands (Pose_sad, Pose_listen ...), built from each rig's joints like the Idle and Talk clips, and added to every
    /// character's controller. The dialogue plays them through the act and pose commands (ActingCommands).
    /// <para>One set of gestures serves the hare, the deer and the neighbours: they share joint names (Torso,
    /// Torso/Head, Torso/ArmFront, the ears). A joint a character lacks is simply left out. Directions match the other
    /// clips: arm forward and up is positive, head up is positive, ears back are positive, the torso leaning forward is
    /// negative.</para>
    /// </summary>
    internal static partial class CharacterKit
    {
        const string ActHead = "Torso/Head";
        const string ActEarFront = ActHead + "/EarFront", ActEarBack = ActHead + "/EarBack";
        const string ActArmFront = "Torso/ArmFront", ActArmBack = "Torso/ArmBack";

        sealed class Acting
        {
            public float Length;
            public bool Loop;
            public System.Action<ClipBuilder, Rig> Build;
        }

        /// <summary>Gestures played once, by name (state Act_{name}).</summary>
        static readonly Dictionary<string, Acting> Gestures = new Dictionary<string, Acting>
        {
            ["nod"] = new Acting { Length = 1.0f, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, 0f, 0.2f, -11f, 0.45f, 1f, 0.7f, -8f, 1f, 0f);
                b.Lift("Torso", 0f, 0f, 0.2f, -0.008f, 0.45f, 0f, 0.7f, -0.006f, 1f, 0f);
            } },
            ["shake"] = new Acting { Length = 1.1f, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, 0f, 0.12f, -4f, 0.27f, 5f, 0.42f, -5f, 0.57f, 5f, 0.72f, -3f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.2f, 6f, 0.35f, -6f, 0.5f, 6f, 0.65f, -4f, 1f, 0f);
                Turn(b, r, ActEarBack, 0f, 0f, 0.25f, 5f, 0.4f, -5f, 0.55f, 5f, 0.7f, -3f, 1f, 0f);
            } },
            ["laugh"] = new Acting { Length = 1.5f, Build = (b, r) =>
            {
                Turn(b, r, "Torso", 0f, 0f, 0.15f, 5f, 0.85f, 5f, 1f, 0f);
                b.Lift("Torso", 0f, 0f, 0.12f, 0.025f, 0.24f, 0f, 0.36f, 0.025f, 0.48f, 0f, 0.6f, 0.022f, 0.72f, 0f, 0.84f, 0.015f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.15f, 12f, 0.85f, 10f, 1f, 0f);
                Turn(b, r, ActArmFront, 0f, 0f, 0.2f, 40f, 0.8f, 40f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.2f, -6f, 0.8f, -6f, 1f, 0f);
                Turn(b, r, "Torso/Tail", 0f, 0f, 0.2f, 12f, 0.4f, -6f, 0.6f, 10f, 1f, 0f);
            } },
            ["sigh"] = new Acting { Length = 2.2f, Build = (b, r) =>
            {
                b.Lift("Torso", 0f, 0f, 0.3f, 0.02f, 0.6f, -0.02f, 0.85f, -0.02f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.3f, 2f, 0.6f, -4f, 0.85f, -4f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.3f, 4f, 0.6f, -10f, 0.85f, -10f, 1f, 0f);
                Turn(b, r, ActArmFront, 0f, 0f, 0.6f, -4f, 0.85f, -4f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.6f, 12f, 0.85f, 12f, 1f, 0f);
                Turn(b, r, ActEarBack, 0f, 0f, 0.6f, 10f, 0.85f, 10f, 1f, 0f);
            } },
            ["shrug"] = new Acting { Length = 1.3f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.3f, 38f, 0.7f, 38f, 1f, 0f);
                Turn(b, r, ActArmBack, 0f, 0f, 0.3f, -30f, 0.7f, -30f, 1f, 0f);
                b.Lift("Torso", 0f, 0f, 0.3f, 0.025f, 0.7f, 0.025f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.3f, 7f, 0.7f, 7f, 1f, 0f);
            } },
            ["wave"] = new Acting { Length = 2.0f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.15f, 172f, 0.27f, 152f, 0.39f, 172f, 0.51f, 152f, 0.63f, 172f, 0.75f, 165f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.15f, 5f, 0.75f, 5f, 1f, 0f);
                b.Lift("Torso", 0f, 0f, 0.15f, 0.01f, 0.75f, 0.01f, 1f, 0f);
            } },
            ["point"] = new Acting { Length = 1.8f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.2f, 95f, 0.8f, 95f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.2f, 4f, 0.8f, 4f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.2f, -3f, 0.8f, -3f, 1f, 0f);
            } },
            ["reach"] = new Acting { Length = 1.8f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.25f, 70f, 0.8f, 70f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.25f, -5f, 0.8f, -5f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.25f, -3f, 0.8f, -3f, 1f, 0f);
            } },
            ["surprised"] = new Acting { Length = 1.2f, Build = (b, r) =>
            {
                b.Lift("Torso", 0f, 0f, 0.12f, 0.05f, 0.3f, 0.02f, 0.8f, 0.01f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.12f, 10f, 0.8f, 6f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.12f, -12f, 0.8f, -8f, 1f, 0f);
                Turn(b, r, ActEarBack, 0f, 0f, 0.12f, -10f, 0.8f, -6f, 1f, 0f);
                Turn(b, r, ActArmFront, 0f, 0f, 0.12f, 25f, 0.8f, 15f, 1f, 0f);
                Turn(b, r, ActArmBack, 0f, 0f, 0.12f, -20f, 0.8f, -10f, 1f, 0f);
            } },
            ["look_up"] = new Acting { Length = 2.6f, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, 0f, 0.2f, 16f, 0.8f, 16f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.2f, 6f, 0.8f, 6f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.2f, 3f, 0.8f, 3f, 1f, 0f);
            } },
            ["look_down"] = new Acting { Length = 2.6f, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, 0f, 0.2f, -15f, 0.8f, -15f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.2f, 10f, 0.8f, 10f, 1f, 0f);
                Turn(b, r, ActEarBack, 0f, 0f, 0.2f, 8f, 0.8f, 8f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.2f, -3f, 0.8f, -3f, 1f, 0f);
            } },
            ["think"] = new Acting { Length = 2.6f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.2f, 125f, 0.8f, 125f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.2f, -6f, 0.5f, -4f, 0.8f, -6f, 1f, 0f);
            } },
            ["shy"] = new Acting { Length = 2.6f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.2f, -25f, 0.8f, -25f, 1f, 0f);
                Turn(b, r, ActArmBack, 0f, 0f, 0.2f, -15f, 0.8f, -15f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.2f, -9f, 0.8f, -9f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.35f, 2f, 0.6f, -2f, 0.8f, 1f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.2f, 14f, 0.8f, 14f, 1f, 0f);
            } },
            ["excited"] = new Acting { Length = 1.3f, Build = (b, r) =>
            {
                b.Lift("Torso", 0f, 0f, 0.15f, 0.06f, 0.3f, 0f, 0.45f, 0.06f, 0.6f, 0f, 1f, 0f);
                Turn(b, r, ActArmFront, 0f, 0f, 0.15f, 50f, 0.45f, 60f, 0.75f, 30f, 1f, 0f);
                Turn(b, r, ActArmBack, 0f, 0f, 0.15f, 40f, 0.45f, 50f, 0.75f, 20f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.15f, -8f, 0.6f, -8f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.15f, 8f, 0.6f, 8f, 1f, 0f);
                Turn(b, r, "Torso/Tail", 0f, 0f, 0.15f, 18f, 0.3f, -8f, 0.45f, 18f, 0.6f, -6f, 1f, 0f);
            } },
            ["hug"] = new Acting { Length = 2.6f, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 0f, 0.18f, 88f, 0.85f, 88f, 1f, 0f);
                Turn(b, r, ActArmBack, 0f, 0f, 0.18f, 80f, 0.85f, 80f, 1f, 0f);
                Turn(b, r, "Torso", 0f, 0f, 0.18f, -7f, 0.85f, -7f, 1f, 0f);
                Turn(b, r, ActHead, 0f, 0f, 0.18f, -8f, 0.85f, -8f, 1f, 0f);
                Turn(b, r, ActEarFront, 0f, 0f, 0.18f, 8f, 0.85f, 8f, 1f, 0f);
            } },
        };

        /// <summary>Poses held while a line lands (state Pose_{name}), looping with a slow breath.</summary>
        static readonly Dictionary<string, Acting> Poses = new Dictionary<string, Acting>
        {
            ["sad"] = new Acting { Length = 3f, Loop = true, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, -20f, 0.5f, -22f, 1f, -20f);
                Turn(b, r, "Torso", 0f, -6f, 0.5f, -7f, 1f, -6f);
                b.Lift("Torso", 0f, -0.02f, 0.5f, -0.028f, 1f, -0.02f);
                Turn(b, r, ActEarFront, 0f, 26f, 0.5f, 28f, 1f, 26f);
                Turn(b, r, ActEarBack, 0f, 22f, 0.5f, 24f, 1f, 22f);
                Turn(b, r, ActArmFront, 0f, -4f, 1f, -4f);
            } },
            ["listen"] = new Acting { Length = 3f, Loop = true, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, 5f, 0.5f, 7f, 1f, 5f);
                Turn(b, r, ActEarFront, 0f, -6f, 0.5f, -4f, 1f, -6f);
                b.Lift("Torso", 0f, 0f, 0.5f, 0.01f, 1f, 0f);
            } },
            ["look_down"] = new Acting { Length = 3f, Loop = true, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, -14f, 0.5f, -15f, 1f, -14f);
                Turn(b, r, ActEarFront, 0f, 10f, 1f, 10f);
                Turn(b, r, "Torso", 0f, -3f, 1f, -3f);
            } },
            ["look_up"] = new Acting { Length = 3f, Loop = true, Build = (b, r) =>
            {
                Turn(b, r, ActHead, 0f, 16f, 0.5f, 17f, 1f, 16f);
                Turn(b, r, ActEarFront, 0f, 6f, 1f, 6f);
                Turn(b, r, "Torso", 0f, 3f, 1f, 3f);
            } },
            ["think"] = new Acting { Length = 3f, Loop = true, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, 125f, 0.5f, 122f, 1f, 125f);
                Turn(b, r, ActHead, 0f, -6f, 0.5f, -4f, 1f, -6f);
            } },
            ["shy"] = new Acting { Length = 3f, Loop = true, Build = (b, r) =>
            {
                Turn(b, r, ActArmFront, 0f, -25f, 1f, -25f);
                Turn(b, r, ActArmBack, 0f, -15f, 1f, -15f);
                Turn(b, r, ActHead, 0f, -9f, 0.5f, -10f, 1f, -9f);
                Turn(b, r, ActEarFront, 0f, 14f, 1f, 14f);
                Turn(b, r, "Torso", 0f, 0f, 0.5f, 2f, 1f, 0f);
            } },
        };

        internal static IEnumerable<string> GestureNames => Gestures.Keys;
        internal static IEnumerable<string> PoseNames => Poses.Keys;

        /// <summary>Turns a joint only if this rig has it (not every character has ears, a tail or a back arm).</summary>
        static void Turn(ClipBuilder builder, Rig rig, string path, params float[] fractionThenDegrees)
        {
            if (rig.RestAngle.ContainsKey(path))
                builder.Turn(path, fractionThenDegrees);
        }

        /// <summary>
        /// Adds every gesture and pose this controller lacks, each built from the rig's joints and saved beside the
        /// character's other clips. Every clip holds all the rig's joints, so a gesture never leaves a limb where the
        /// last state put it.
        /// </summary>
        internal static void EnsureActingStates(AnimatorController controller, string character, Rig rig)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            var existing = new HashSet<string>(machine.states.Select(s => s.state.name));
            string[] joints = rig.RestAngle.Keys.Where(path => !path.EndsWith("Lid")).ToArray();
            string lid = rig.RestAngle.Keys.FirstOrDefault(path => path.EndsWith("Lid"));
            bool changed = false;

            void Add(string prefix, string name, Acting acting)
            {
                string state = prefix + name, clipName = $"{character}_{state}";
                var builder = new ClipBuilder(rig, acting.Length, acting.Loop).Still(joints);
                acting.Build(builder, rig);
                if (lid != null)
                    builder.Blink(lid, 0.82f);
                // An existing clip is rewritten in place, so tuning a gesture reaches every controller on rebuild.
                var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimationFolder}/{character}/{clipName}.anim");
                if (saved != null)
                {
                    EditorUtility.CopySerialized(builder.Clip, saved);
                    saved.name = clipName;
                    EditorUtility.SetDirty(saved);
                }
                if (existing.Contains(state))
                    return;
                AnimationClip clip = saved != null ? saved : SaveClip(character, clipName, builder.Clip);
                SceneKit.AddState(machine, state, clip);
                changed = true;
            }

            foreach (KeyValuePair<string, Acting> gesture in Gestures)
                Add("Act_", gesture.Key, gesture.Value);
            foreach (KeyValuePair<string, Acting> pose in Poses)
                Add("Pose_", pose.Key, pose.Value);
            if (changed)
                EditorUtility.SetDirty(controller);
        }
    }
}
