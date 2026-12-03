using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The neighbours on the narrator's street, built the same way as the narrator and Someone: painted parts on
    /// joints. One parametric body covers all three, with a different head, ears, tail and clothes for each.
    /// <list type="bullet">
    /// <item>Mrs Pell, a ewe: keeps the corner shop and lets the room above it every October. Wren's oldest friend.</item>
    /// <item>Mr Brock, a badger: the postman, in a navy jacket and cap, with a satchel.</item>
    /// <item>Pip, a young red squirrel in a yellow raincoat, who grows up a little each autumn.</item>
    /// </list>
    /// </summary>
    internal static partial class CharacterKit
    {
        internal enum Ears { Round, Tufted, Floppy }
        internal enum Face { Plain, Badger, Sheep }

        internal sealed class Neighbour
        {
            public string Name;
            public Palette Colours;
            public Ears Ears;
            public Face Face;
            public bool BushyTail, Cap, Apron, Satchel;
            public float BodyWidth = 0.2f;
        }

        internal static readonly Neighbour Pell = new Neighbour
        {
            Name = "Pell", Ears = Ears.Floppy, Face = Face.Sheep, Apron = true, BodyWidth = 0.23f,
            Colours = new Palette
            {
                Fur = new Color(0.36f, 0.28f, 0.24f), FurShade = new Color(0.27f, 0.21f, 0.18f),
                Cream = new Color(0.95f, 0.92f, 0.84f), Inner = new Color(0.78f, 0.56f, 0.52f),
                Cloth = new Color(0.36f, 0.48f, 0.40f), ClothShade = new Color(0.28f, 0.37f, 0.31f),
                Accent = new Color(0.94f, 0.90f, 0.80f), AccentShade = new Color(0.82f, 0.78f, 0.68f),
                Dark = new Color(0.12f, 0.10f, 0.09f), Nose = new Color(0.20f, 0.15f, 0.13f)
            }
        };

        internal static readonly Neighbour Brock = new Neighbour
        {
            Name = "Brock", Ears = Ears.Round, Face = Face.Badger, Cap = true, Satchel = true, BodyWidth = 0.24f,
            Colours = new Palette
            {
                Fur = new Color(0.56f, 0.56f, 0.56f), FurShade = new Color(0.42f, 0.42f, 0.43f),
                Cream = new Color(0.95f, 0.95f, 0.93f), Inner = new Color(0.30f, 0.28f, 0.28f),
                Cloth = new Color(0.20f, 0.26f, 0.40f), ClothShade = new Color(0.15f, 0.19f, 0.30f),
                Accent = new Color(0.56f, 0.38f, 0.22f), AccentShade = new Color(0.44f, 0.29f, 0.17f),
                Dark = new Color(0.10f, 0.09f, 0.09f), Nose = new Color(0.10f, 0.09f, 0.09f)
            }
        };

        internal static readonly Neighbour Pip = new Neighbour
        {
            Name = "Pip", Ears = Ears.Tufted, Face = Face.Plain, BushyTail = true, BodyWidth = 0.19f,
            Colours = new Palette
            {
                Fur = new Color(0.80f, 0.42f, 0.20f), FurShade = new Color(0.64f, 0.31f, 0.14f),
                Cream = new Color(0.97f, 0.88f, 0.74f), Inner = new Color(0.90f, 0.62f, 0.52f),
                Cloth = new Color(0.95f, 0.78f, 0.24f), ClothShade = new Color(0.80f, 0.62f, 0.16f),
                Accent = new Color(0.30f, 0.30f, 0.34f), AccentShade = new Color(0.22f, 0.22f, 0.25f),
                Dark = new Color(0.13f, 0.10f, 0.09f), Nose = new Color(0.30f, 0.18f, 0.16f)
            }
        };

        static List<Part> NeighbourParts(Neighbour who)
        {
            Palette c = who.Colours;
            var parts = new List<Part>();
            Color clear = Color.clear;
            float w = who.BodyWidth;

            parts.Add(new Part
            {
                Name = "Leg", Width = 0.3f, Height = 0.56f, Pivot = new Vector2(0.4f, 0.5f / 0.56f),
                Paint = p =>
                {
                    Color col = Tone(p, q => Taper(q, 0.12f, 0.5f, 0.12f, 0.1f, 0.075f, 0.06f), who.Apron ? c.Fur : c.ClothShade, c.FurShade, clear, 0.02f);
                    return Tone(p, q => Ellipse(q, 0.16f, 0.05f, 0.12f, 0.05f), c.Dark, c.Dark, col, 0.01f);
                }
            });

            parts.Add(new Part
            {
                Name = "Torso", Width = w * 2f + 0.16f, Height = 0.6f, Pivot = new Vector2(0.5f, 0.06f),
                Paint = p =>
                {
                    float cx = w + 0.08f;
                    // One pear shape: narrow shoulders under the neck, flaring to the hem.
                    bool Body(Vector2 q) => Taper(q, cx, 0.44f, cx, 0.16f, w * 0.62f, w * 0.95f) || Ellipse(q, cx, 0.12f, w + 0.03f, 0.11f);
                    Color col = Tone(p, Body, c.Cloth, c.ClothShade, clear, 0.04f);
                    if (!Body(p))
                        return col;
                    if (who.Apron && p.x > cx - w * 0.2f && p.y < 0.44f)
                        col = Mathf.Abs(p.y - 0.36f) < 0.012f ? c.AccentShade : c.Accent;
                    if (who.Satchel && Mathf.Abs((p.x - cx * 0.4f) - (0.55f - p.y) * 0.8f) < 0.022f)
                        col = c.Accent;
                    if (who.Cap && Ellipse(p, cx + w * 0.55f, 0.42f, 0.03f, 0.025f))
                        col = new Color(0.86f, 0.74f, 0.36f);
                    for (int i = 0; i < 3 && !who.Apron; i++)
                        if (Ellipse(p, cx + w * 0.6f, 0.38f - i * 0.11f, 0.014f, 0.014f))
                            col = c.Accent;
                    return col;
                }
            });

            parts.Add(new Part
            {
                Name = "Arm", Width = 0.22f, Height = 0.44f, Pivot = new Vector2(0.5f, 0.9f),
                Paint = p =>
                {
                    Color col = Tone(p, q => Taper(q, 0.11f, 0.39f, 0.11f, 0.11f, 0.065f, 0.058f), c.Cloth, c.ClothShade, clear, 0.03f);
                    return Tone(p, q => Ellipse(q, 0.115f, 0.065f, 0.05f, 0.055f), c.Fur, c.FurShade, col, 0.015f);
                }
            });

            parts.Add(new Part
            {
                Name = "Head", Width = 0.56f, Height = 0.5f, Pivot = new Vector2(0.24f / 0.56f, 0.05f / 0.5f),
                Paint = p =>
                {
                    // A high collar in the coat's colour, widening into the shoulders, so the head sits on the body
                    // instead of floating above it and the clothes run up to the chin in one shape.
                    Color col = Over(clear, Taper(p, 0.25f, 0.0f, 0.24f, 0.14f, 0.1f, 0.065f), c.Cloth);
                    if (who.Face == Face.Sheep)
                    {
                        // A cloud of wool around a dark, long face.
                        bool Wool(Vector2 q)
                        {
                            for (int i = 0; i < 7; i++)
                            {
                                float a = i / 7f * Mathf.PI * 2f;
                                if (Ellipse(q, 0.22f + Mathf.Cos(a) * 0.11f, 0.27f + Mathf.Sin(a) * 0.1f, 0.08f, 0.075f))
                                    return true;
                            }
                            return Ellipse(q, 0.22f, 0.27f, 0.13f, 0.12f);
                        }
                        col = Tone(p, Wool, c.Cream, c.AccentShade, col, 0.03f);
                        col = Tone(p, q => Taper(q, 0.27f, 0.22f, 0.44f, 0.14f, 0.09f, 0.06f), c.Fur, c.FurShade, col, 0.02f);
                        col = Over(col, Ellipse(p, 0.46f, 0.15f, 0.025f, 0.02f), c.Nose);
                        col = Over(col, Ellipse(p, 0.33f, 0.235f, 0.024f, 0.026f), c.Dark);
                        col = Over(col, Ellipse(p, 0.338f, 0.243f, 0.008f, 0.009f), Color.white);
                        // Reading glasses on a chain.
                        float ring = (p - new Vector2(0.33f, 0.235f)).magnitude;
                        return Over(col, ring > 0.044f && ring < 0.052f, new Color(0.62f, 0.52f, 0.30f));
                    }

                    bool Skull(Vector2 q) => Ellipse(q, 0.24f, 0.22f, 0.18f, 0.16f) || Ellipse(q, 0.37f, 0.17f, 0.12f, 0.09f);
                    col = Tone(p, Skull, c.Fur, c.FurShade, col, 0.03f);
                    if (who.Face == Face.Badger && Skull(p))
                    {
                        // White face with a dark band through each eye.
                        col = c.Cream;
                        float band = Mathf.Abs(p.y - 0.2f - (p.x - 0.3f) * 0.25f);
                        if (band < 0.045f && p.x > 0.12f && p.x < 0.42f)
                            col = c.Dark;
                    }
                    else
                    {
                        col = Over(col, Ellipse(p, 0.38f, 0.15f, 0.09f, 0.065f) && Skull(p), c.Cream);
                    }
                    col = Over(col, Ellipse(p, 0.49f, 0.17f, 0.024f, 0.022f), c.Nose);
                    col = Over(col, Ellipse(p, 0.32f, 0.245f, 0.03f, 0.034f), who.Face == Face.Badger ? new Color(0.2f, 0.18f, 0.18f) : c.Dark);
                    col = Over(col, Ellipse(p, 0.332f, 0.258f, 0.01f, 0.011f), Color.white);
                    return col;
                }
            });

            parts.Add(new Part
            {
                Name = "Ear", Width = 0.16f, Height = who.Ears == Ears.Tufted ? 0.26f : 0.16f, Pivot = new Vector2(0.5f, 0.08f),
                Paint = p =>
                {
                    Color col;
                    switch (who.Ears)
                    {
                        case Ears.Tufted:
                            col = Tone(p, q => Taper(q, 0.08f, 0.03f, 0.08f, 0.17f, 0.06f, 0.025f), c.Fur, c.FurShade, clear, 0.015f);
                            col = Over(col, Taper(p, 0.08f, 0.04f, 0.08f, 0.13f, 0.03f, 0.012f), c.Inner);
                            // The tuft.
                            return Over(col, Taper(p, 0.08f, 0.17f, 0.1f, 0.25f, 0.025f, 0.006f), c.FurShade);
                        case Ears.Floppy:
                            col = Tone(p, q => Ellipse(q, 0.08f, 0.08f, 0.07f, 0.045f), c.Fur, c.FurShade, clear, 0.012f);
                            return Over(col, Ellipse(p, 0.085f, 0.085f, 0.04f, 0.02f), c.Inner);
                        default:
                            col = Tone(p, q => Ellipse(q, 0.08f, 0.07f, 0.06f, 0.055f), c.Fur, c.FurShade, clear, 0.012f);
                            return Over(col, Ellipse(p, 0.08f, 0.07f, 0.03f, 0.028f), c.Inner);
                    }
                }
            });

            parts.Add(new Part
            {
                Name = "Lid", Width = 0.09f, Height = 0.09f, Pivot = new Vector2(0.5f, 0.5f),
                Paint = p => Over(Over(Color.clear, Ellipse(p, 0.045f, 0.045f, 0.036f, 0.04f), who.Face == Face.Badger ? c.Dark : c.FurShade),
                    Capsule(p, 0.012f, 0.032f, 0.078f, 0.032f, 0.006f), c.Dark)
            });

            if (who.BushyTail)
                parts.Add(new Part
                {
                    Name = "Tail", Width = 0.5f, Height = 0.8f, Pivot = new Vector2(0.75f, 0.06f),
                    Paint = p =>
                    {
                        // A tall S of fur curling up behind.
                        bool Plume(Vector2 q) => Taper(q, 0.36f, 0.06f, 0.18f, 0.4f, 0.08f, 0.15f) || Ellipse(q, 0.26f, 0.6f, 0.17f, 0.16f);
                        Color col = Tone(p, Plume, c.Fur, c.FurShade, clear, 0.04f);
                        return Over(col, Plume(p) && Ellipse(p, 0.3f, 0.62f, 0.09f, 0.08f), Color.Lerp(c.Fur, c.Cream, 0.35f));
                    }
                });

            if (who.Cap)
                parts.Add(new Part
                {
                    Name = "Cap", Width = 0.42f, Height = 0.2f, Pivot = new Vector2(0.4f, 0.1f),
                    Paint = p =>
                    {
                        Color col = Tone(p, q => RoundBox(q, 0.17f, 0.11f, 0.15f, 0.07f, 0.05f), c.Cloth, c.ClothShade, Color.clear, 0.02f);
                        col = Over(col, RoundBox(p, 0.3f, 0.05f, 0.11f, 0.02f, 0.015f), c.Dark);
                        return Over(col, Ellipse(p, 0.24f, 0.12f, 0.025f, 0.02f), new Color(0.86f, 0.74f, 0.36f));
                    }
                });
            return parts;
        }

        /// <summary>A neighbour, feet at the parent's origin, facing right; idle with a breath, a head tilt and a blink.</summary>
        internal static Rig BuildNeighbour(Transform parent, Neighbour who, int sortingBase = 10)
        {
            Rig rig = NewRig(parent, sortingBase);
            Dictionary<string, Part> p = Index(NeighbourParts(who));
            string name = who.Name;
            int o = sortingBase;
            float torsoWidth = who.BodyWidth * 2f + 0.16f, centre = torsoWidth * 0.5f;

            Attach(rig, name, p, null, "LegBack", "Leg", new Vector2(-0.06f, 0.52f), 0f, o + 1, true);
            var hips = Attach(rig, name, p, null, "Torso", "Torso", new Vector2(0f, 0.48f), 0f, o + 5);
            if (who.BushyTail)
                Attach(rig, name, p, hips, "Tail", "Tail", new Vector2(centre - who.BodyWidth * 0.7f, 0.08f), 0f, o, false);
            Attach(rig, name, p, hips, "ArmBack", "Arm", new Vector2(centre - who.BodyWidth * 0.3f, 0.47f), 0f, o + 2, true);
            Attach(rig, name, p, null, "LegFront", "Leg", new Vector2(0.06f, 0.52f), 0f, o + 4);
            var head = Attach(rig, name, p, hips, "Head", "Head", new Vector2(centre + 0.02f, 0.55f), 0f, o + 8);
            float earY = who.Face == Face.Sheep ? 0.3f : 0.34f;
            Attach(rig, name, p, head, "EarBack", "Ear", new Vector2(0.17f, earY), who.Ears == Ears.Floppy ? 60f : 14f, o + 6, true);
            Attach(rig, name, p, head, "EarFront", "Ear", new Vector2(0.24f, earY + 0.02f), who.Ears == Ears.Floppy ? -40f : 4f, o + 10);
            var lid = Attach(rig, name, p, head, "Lid", "Lid", new Vector2(who.Face == Face.Sheep ? 0.33f : 0.32f, who.Face == Face.Sheep ? 0.235f : 0.245f), 0f, o + 9);
            lid.Transform.GetComponent<SpriteRenderer>().enabled = false;
            if (who.Cap)
                Attach(rig, name, p, head, "Cap", "Cap", new Vector2(0.22f, 0.33f), 0f, o + 11);
            Attach(rig, name, p, hips, "ArmFront", "Arm", new Vector2(centre + who.BodyWidth * 0.4f, 0.46f), 0f, o + 13);

            rig.Animator = rig.Root.gameObject.AddComponent<Animator>();
            var controller = (AnimatorController)EnsureNeighbourController(rig, who);
            EnsureTalkState(controller, who.Name, () => TalkClip(rig, who.BushyTail ? 1.1f : 1.6f, 5f, 30f).Clip);
            EnsureActingStates(controller, who.Name, rig);
            rig.Animator.runtimeAnimatorController = controller;
            return rig;
        }

        static RuntimeAnimatorController EnsureNeighbourController(Rig rig, Neighbour who)
        {
            string path = $"{AnimationFolder}/{who.Name}/{who.Name}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
                return existing;

            const string head = "Torso/Head";
            var builder = new ClipBuilder(rig, who.BushyTail ? 2.4f : 4f, true)
                .Still("LegBack", "LegFront", "Torso/ArmBack")
                .Lift("Torso", 0f, 0f, 0.5f, 0.012f, 1f, 0f)
                .Turn("Torso", 0f, 0f, 1f, 0f)
                .Turn(head, 0f, 0f, 0.3f, 3f, 0.6f, -2f, 1f, 0f)
                .Turn("Torso/ArmFront", 0f, 0f, 0.5f, 4f, 1f, 0f)
                .Turn(head + "/EarFront", 0f, 0f, 0.4f, 6f, 0.8f, -3f, 1f, 0f)
                .Turn(head + "/EarBack", 0f, 0f, 0.5f, 4f, 1f, 0f)
                .Blink(head + "/Lid", 0.7f);
            if (who.BushyTail)
                builder.Turn("Torso/Tail", 0f, 0f, 0.25f, 8f, 0.5f, -4f, 0.75f, 6f, 1f, 0f)
                    .Lift("Torso", 0f, 0f, 0.25f, 0.03f, 0.5f, 0f, 0.75f, 0.03f, 1f, 0f);
            AnimationClip idle = SaveClip(who.Name, who.Name + "_Idle", builder.Clip);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.layers[0].stateMachine.defaultState = SceneKit.AddState(controller.layers[0].stateMachine, "Idle", idle);
            return controller;
        }
    }
}
