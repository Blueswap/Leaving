using System;
using Leaving.Minigames;
using Leaving.Minigames.MoonBattle;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The pictures for the pretend moon battle, drawn the way Someone draws: waxy crayon with paper showing between the
    /// streaks, wobbly outlines, nothing straight. The moon in its four phases, hearts full and empty, the six faces of
    /// the die, and a doodle for each move. They sit on one small slip of paper in the corner of the park, not a screen
    /// of their own. Each is painted once into Art/Sprites/Battle; delete a PNG to paint it again.
    /// </summary>
    internal static class BattleArt
    {
        const string Folder = "Battle";

        static readonly Color Graphite = new Color(0.30f, 0.27f, 0.34f);
        static readonly Color Yellow = new Color(0.96f, 0.80f, 0.26f);
        static readonly Color Orange = new Color(0.93f, 0.52f, 0.16f);
        static readonly Color Red = new Color(0.80f, 0.24f, 0.16f);
        static readonly Color Green = new Color(0.42f, 0.62f, 0.30f);
        static readonly Color Lilac = new Color(0.58f, 0.56f, 0.76f);
        static readonly Color Night = new Color(0.22f, 0.20f, 0.34f);

        internal static readonly string[] MoveIds = { "lunar_spear", "pumpkin_shield", "shadow_step", "bat_swarm", "harvest_glare", "cloak_of_leaves" };

        // ---------------------------------------------------------------- crayon helpers (unit square)

        /// <summary>Crayon: waxy diagonal streaks with paper showing between them.</summary>
        static float Wax(float u, float v, int seed)
        {
            float streak = Noise(Mathf.Repeat(u * 0.35f + v * 0.9f, 1f), Mathf.Repeat(v * 0.12f - u * 0.05f, 1f), 60, 60, seed);
            return Mathf.Clamp01(0.55f + (streak - 0.3f) * 1.8f);
        }

        static Color Over(Color under, Color ink, float cover)
        {
            cover = Mathf.Clamp01(cover);
            float a = cover + under.a * (1f - cover);
            if (a <= 0f)
                return Color.clear;
            Color mixed = (new Color(ink.r, ink.g, ink.b) * cover + new Color(under.r, under.g, under.b) * under.a * (1f - cover)) / a;
            mixed.a = a;
            return mixed;
        }

        /// <summary>Soft edge coverage from a signed distance (negative inside).</summary>
        static float Edge(float distance) => Mathf.Clamp01(0.5f - distance / 0.016f);

        static float Wobble(float u, float v, int seed) => (Noise(u, v, 9, 9, seed) - 0.5f) * 0.03f;

        static float Segment(float u, float v, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a, p = new Vector2(u, v) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
            return (p - ab * t).magnitude;
        }

        static float Circle(float u, float v, Vector2 centre, float radius, int seed) =>
            (new Vector2(u, v) - centre).magnitude - radius + Wobble(u, v, seed);

        /// <summary>A line of this half-width, coverage 0 to 1.</summary>
        static float Line(float u, float v, Vector2 a, Vector2 b, float width, int seed) =>
            Edge(Segment(u, v, a, b) + Wobble(u, v, seed) - width);

        static float Ring(float distance, float width) => Edge(Mathf.Abs(distance) - width);

        /// <summary>Fills a shape in crayon and then goes round it in a darker line.</summary>
        static Color Draw(Color under, float signedDistance, Color fill, Color outline, int seed, float u, float v, float lineWidth = 0.012f)
        {
            under = Over(under, fill, Edge(signedDistance) * Wax(u, v, seed));
            return Over(under, outline, Ring(signedDistance, lineWidth) * (0.75f + 0.25f * Wax(u + 0.3f, v, seed + 1)));
        }

        static Sprite Paint(string name, int size, Func<float, float, Color> paint)
        {
            System.IO.Directory.CreateDirectory($"{Root}/Art/Sprites/{Folder}");
            return EnsureSprite($"{Folder}/{name}", size, size, 100f, paint);
        }

        // ---------------------------------------------------------------- the moon

        internal static Sprite Moon(MoonPhase phase) => Paint($"Moon_{phase}", 128, (u, v) =>
        {
            Vector2 centre = new Vector2(0.5f, 0.5f);
            float disc = Circle(u, v, centre, 0.4f, 3);
            Color c = Color.clear;
            // The whole moon is always there, dim, as the part of it nobody can see.
            c = Over(c, Lilac, Edge(disc) * Wax(u, v, 4) * 0.55f);
            float lit;
            switch (phase)
            {
                case MoonPhase.New: lit = 0f; break;
                case MoonPhase.Crescent: lit = Edge(Mathf.Max(disc, -Circle(u, v, centre + new Vector2(-0.14f, 0.02f), 0.36f, 5))); break;
                case MoonPhase.Half: lit = Edge(Mathf.Max(disc, 0.5f - u)); break;
                default: lit = Edge(disc); break;
            }
            c = Over(c, Yellow, lit * Wax(u, v, 6));
            return Over(c, Graphite, Ring(disc, 0.011f) * (0.75f + 0.25f * Wax(u + 0.3f, v, 7)));
        });

        // ---------------------------------------------------------------- hearts and the die

        static float HeartDistance(float u, float v)
        {
            float x = (u - 0.5f) * 2.6f, y = (v - 0.45f) * 2.6f + 0.1f;
            float a = x * x + y * y - 1f;
            return (a * a * a - x * x * y * y * y) * 0.12f;
        }

        internal static Sprite Heart(bool full) => Paint(full ? "Heart_Full" : "Heart_Empty", 64, (u, v) =>
        {
            float d = HeartDistance(u + Wobble(u, v, 11), v);
            Color c = Color.clear;
            if (full)
                return Draw(c, d, Red, new Color(0.45f, 0.10f, 0.10f), 12, u, v, 0.014f);
            c = Over(c, Lilac, Edge(d) * Wax(u, v, 13) * 0.18f);
            return Over(c, Lilac, Ring(d, 0.011f) * 0.8f);
        });

        static readonly Vector2[][] Pips =
        {
            new[] { new Vector2(0.5f, 0.5f) },
            new[] { new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.7f) },
            new[] { new Vector2(0.3f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(0.7f, 0.7f) },
            new[] { new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.3f), new Vector2(0.3f, 0.7f), new Vector2(0.7f, 0.7f) },
            new[] { new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(0.3f, 0.7f), new Vector2(0.7f, 0.7f) },
            new[] { new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.3f), new Vector2(0.3f, 0.5f), new Vector2(0.7f, 0.5f), new Vector2(0.3f, 0.7f), new Vector2(0.7f, 0.7f) }
        };

        internal static Sprite DieFace(int face) => Paint($"Die_{face}", 96, (u, v) =>
        {
            float dx = Mathf.Abs(u - 0.5f) - 0.34f, dy = Mathf.Abs(v - 0.5f) - 0.34f;
            float box = Mathf.Max(dx, dy) - 0.06f + Wobble(u, v, 20 + face);
            Color c = Over(Color.clear, new Color(0.99f, 0.97f, 0.90f), Edge(box));
            c = Over(c, Orange, Edge(box) * Wax(u, v, 21) * 0.25f);
            c = Over(c, Night, Ring(box, 0.013f) * (0.75f + 0.25f * Wax(u + 0.3f, v, 22)));
            foreach (Vector2 pip in Pips[face - 1])
                c = Over(c, Night, Edge(Circle(u, v, pip, 0.065f, 23 + face)) * (0.8f + 0.2f * Wax(u, v, 24)));
            return c;
        });

        // ---------------------------------------------------------------- the move doodles

        internal static Sprite Doodle(string id) => Paint($"Doodle_{id}", 128, (u, v) =>
        {
            Color c = Color.clear;
            switch (id)
            {
                case "lunar_spear":
                {
                    // A long spear, tip up and to the right, with a little crescent where the head would be.
                    Vector2 a = new Vector2(0.18f, 0.18f), b = new Vector2(0.74f, 0.74f);
                    c = Over(c, new Color(0.55f, 0.38f, 0.22f), Line(u, v, a, b, 0.022f, 31) * Wax(u, v, 32));
                    c = Draw(c, Circle(u, v, new Vector2(0.79f, 0.79f), 0.075f, 33), Yellow, Graphite, 34, u, v);
                    float crescent = Mathf.Max(Circle(u, v, new Vector2(0.28f, 0.78f), 0.12f, 35), -Circle(u, v, new Vector2(0.32f, 0.80f), 0.1f, 36));
                    return Draw(c, crescent, Yellow, Graphite, 37, u, v);
                }
                case "pumpkin_shield":
                {
                    float body = Circle(u, v, new Vector2(0.5f, 0.46f), 0.34f, 41);
                    c = Draw(c, body, Orange, new Color(0.50f, 0.22f, 0.06f), 42, u, v, 0.015f);
                    c = Over(c, new Color(0.55f, 0.28f, 0.08f), Line(u, v, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.78f), 0.008f, 43) * 0.5f * Edge(body));
                    c = Over(c, Green, Line(u, v, new Vector2(0.5f, 0.78f), new Vector2(0.56f, 0.9f), 0.025f, 44));
                    foreach (float x in new[] { 0.38f, 0.62f })
                        c = Over(c, Night, Edge(Circle(u, v, new Vector2(x, 0.56f), 0.05f, 45)));
                    c = Over(c, Night, Line(u, v, new Vector2(0.38f, 0.34f), new Vector2(0.5f, 0.3f), 0.016f, 46));
                    c = Over(c, Night, Line(u, v, new Vector2(0.5f, 0.3f), new Vector2(0.62f, 0.34f), 0.016f, 47));
                    return c;
                }
                case "shadow_step":
                {
                    // Two footprints going away, and dashes where the feet were.
                    foreach ((Vector2 at, int seed) in new[] { (new Vector2(0.34f, 0.3f), 51), (new Vector2(0.62f, 0.62f), 52) })
                    {
                        c = Over(c, Night, Edge(Circle(u, v, at, 0.1f, seed)) * Wax(u, v, seed) * 0.9f);
                        c = Over(c, Night, Edge(Circle(u, v, at + new Vector2(0.02f, 0.14f), 0.05f, seed + 5)) * Wax(u, v, seed) * 0.9f);
                    }
                    for (int i = 0; i < 3; i++)
                        c = Over(c, Lilac, Line(u, v, new Vector2(0.14f + i * 0.1f, 0.62f - i * 0.1f), new Vector2(0.2f + i * 0.1f, 0.66f - i * 0.1f), 0.014f, 55 + i));
                    return c;
                }
                case "bat_swarm":
                {
                    foreach ((Vector2 at, float scale) in new[] { (new Vector2(0.3f, 0.6f), 1f), (new Vector2(0.66f, 0.7f), 0.8f), (new Vector2(0.52f, 0.28f), 0.9f) })
                    {
                        float body = Circle(u, v, at, 0.045f * scale, 61);
                        c = Over(c, Night, Edge(body));
                        foreach (float side in new[] { -1f, 1f })
                        {
                            Vector2 tipPoint = at + new Vector2(side * 0.17f * scale, 0.05f * scale);
                            Vector2 low = at + new Vector2(side * 0.09f * scale, -0.05f * scale);
                            c = Over(c, Night, Line(u, v, at, tipPoint, 0.02f * scale, 62) * Wax(u, v, 63));
                            c = Over(c, Night, Line(u, v, tipPoint, low, 0.016f * scale, 64) * Wax(u, v, 63));
                            c = Over(c, Night, Line(u, v, low, at, 0.016f * scale, 65) * Wax(u, v, 63));
                        }
                    }
                    return c;
                }
                case "harvest_glare":
                {
                    // An eye, harvest-orange, with rays.
                    float almond = Mathf.Abs(v - 0.5f) * 2.6f + Mathf.Abs(u - 0.5f) * Mathf.Abs(u - 0.5f) * 5f - 0.34f;
                    almond *= 0.45f;
                    c = Draw(c, almond + Wobble(u, v, 71), Yellow, Graphite, 72, u, v);
                    c = Draw(c, Circle(u, v, new Vector2(0.5f, 0.5f), 0.11f, 73), Orange, Night, 74, u, v);
                    c = Over(c, Night, Edge(Circle(u, v, new Vector2(0.5f, 0.5f), 0.045f, 75)));
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = (30f + i * 30f) * Mathf.Deg2Rad;
                        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        c = Over(c, Orange, Line(u, v, new Vector2(0.5f, 0.5f) + dir * 0.34f, new Vector2(0.5f, 0.5f) + dir * 0.44f, 0.014f, 76 + i));
                    }
                    return c;
                }
                default:
                {
                    // A cloak of leaves: a bell of overlapping leaves.
                    for (int i = 0; i < 14; i++)
                    {
                        float t = i / 13f;
                        float x = 0.5f + (Hash(i, 3, 14, 14, 81) - 0.5f) * Mathf.Lerp(0.2f, 0.6f, 1f - t);
                        float y = Mathf.Lerp(0.82f, 0.16f, t);
                        Color leaf = i % 3 == 0 ? Orange : i % 3 == 1 ? Red : Yellow;
                        c = Draw(c, Circle(u, v, new Vector2(x, y), 0.095f, 82 + i), leaf, new Color(0.40f, 0.20f, 0.08f), 83 + i, u, v, 0.009f);
                    }
                    return Over(c, Green, Line(u, v, new Vector2(0.42f, 0.86f), new Vector2(0.58f, 0.86f), 0.018f, 99));
                }
            }
        });

        // ---------------------------------------------------------------- the overlay

        internal static MoonBattleConfig EnsureConfig()
        {
            const string path = Root + "/Data/Minigames/MoonBattle_Ch3.asset";
            var config = AssetDatabase.LoadAssetAtPath<MoonBattleConfig>(path);
            if (config != null)
                return config;
            config = MoonBattleConfig.CreateChapter3();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>
        /// The minigame, outside every area, and its slip of paper in the top corner of the canvas: the moon, the die and
        /// the doodle across the top; Someone's hearts, then yours, underneath.
        /// </summary>
        internal static MoonBattleConfig EnsureEpilogueConfig()
        {
            const string path = Root + "/Data/Minigames/MoonBattle_Epilogue.asset";
            var config = AssetDatabase.LoadAssetAtPath<MoonBattleConfig>(path);
            if (config != null)
                return config;
            config = MoonBattleConfig.CreateEpilogue();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        internal static MoonBattleMinigame Build(ChapterRig rig, MoonBattleConfig config, string id = "battle")
        {
            Transform canvas = rig.Canvas.transform;
            var viewObject = new GameObject("MoonBattleView", typeof(RectTransform));
            viewObject.transform.SetParent(canvas, false);
            Stretch((RectTransform)viewObject.transform);

            RectTransform panel = AddPanel(viewObject.transform, "Panel", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -150f), new Vector2(340f, 236f), PanelColor);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            Image moon = AddImage(panel, "Moon", Moon(MoonPhase.New), Color.white, new Vector2(18f, 126f), new Vector2(96f, 96f));
            Image die = AddImage(panel, "Die", DieFace(1), Color.white, new Vector2(134f, 140f), new Vector2(64f, 64f));
            Image doodle = AddImage(panel, "Doodle", Doodle(MoveIds[0]), Color.white, new Vector2(216f, 124f), new Vector2(100f, 100f));
            die.enabled = false;
            doodle.enabled = false;

            Image[] theirs = HeartRow(panel, "Someone", 74f);
            Image[] mine = HeartRow(panel, "Me", 22f);
            HudStyle.Paperize(viewObject.transform);

            var view = viewObject.AddComponent<MoonBattleView>();
            Set(view, "panel", panel.gameObject);
            Set(view, "group", group);
            Set(view, "moon", moon);
            var phases = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
                phases[i] = Moon((MoonPhase)i);
            SetArray(view, "moonPhases", phases);
            SetArray(view, "myHeartImages", mine);
            SetArray(view, "theirHeartImages", theirs);
            Set(view, "heartFull", Heart(true));
            Set(view, "heartEmpty", Heart(false));
            Set(view, "dieImage", die);
            var faces = new UnityEngine.Object[6];
            for (int i = 0; i < 6; i++)
                faces[i] = DieFace(i + 1);
            SetArray(view, "dieFaces", faces);
            Set(view, "doodle", doodle);
            var sprites = new UnityEngine.Object[MoveIds.Length];
            for (int i = 0; i < MoveIds.Length; i++)
                sprites[i] = Doodle(MoveIds[i]);
            SetArray(view, "doodles", sprites);
            var ids = new SerializedObject(view).FindProperty("doodleIds");
            var serialized = ids.serializedObject;
            ids.arraySize = MoveIds.Length;
            for (int i = 0; i < MoveIds.Length; i++)
                ids.GetArrayElementAtIndex(i).stringValue = MoveIds[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var gameObject = new GameObject("MoonBattle");
            var minigame = gameObject.AddComponent<MoonBattleMinigame>();
            Set(minigame, "view", view);
            ValleyKit.AddNamed(rig.Controller, id, minigame, config);
            return minigame;
        }

        static Image[] HeartRow(RectTransform panel, string who, float y)
        {
            TMP_Text label = AddText(panel, who + "Label", 30f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero,
                new Vector2(18f, y + 4f), new Vector2(130f, 40f), Cream);
            label.text = who;
            var hearts = new Image[3];
            for (int i = 0; i < 3; i++)
                hearts[i] = AddImage(panel, $"{who}Heart{i + 1}", Heart(true), Color.white, new Vector2(160f + i * 52f, y), new Vector2(46f, 46f));
            return hearts;
        }
    }
}
