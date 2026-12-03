using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The pictures behind the memories. Each one is staged with the cut-out characters (the hare and the fawn as
    /// children, and Wren) and a few flat props in a hidden preview scene, rendered once and kept as a sprite in
    /// Art/Sprites/Memories. Delete a PNG there to stage it again. Memories.yarn shows them with
    /// <c>&lt;&lt;memory on Photo&gt;&gt;</c>; the picture's name is the memory's name without "Mem_".
    /// </summary>
    internal static class MemoryKit
    {
        const string Folder = Root + "/Art/Sprites/Memories";
        const int Width = 1280, Height = 720;

        internal static readonly string[] Names = { "Photo", "Drawing", "Leaf", "Stone", "BusStop", "Tea", "Map" };

        /// <summary>Every memory picture, staging any that are missing.</summary>
        internal static Sprite[] EnsureAll()
        {
            Stage("Photo", new Color(0.98f, 0.80f, 0.56f), Photo);
            Stage("Drawing", new Color(0.70f, 0.74f, 0.66f), Drawing);
            Stage("Leaf", new Color(0.82f, 0.78f, 0.64f), Leaf);
            Stage("Stone", new Color(0.96f, 0.84f, 0.62f), Stone);
            Stage("BusStop", new Color(0.82f, 0.84f, 0.86f), BusStop);
            Stage("Tea", new Color(0.78f, 0.80f, 0.66f), Tea);
            Stage("Map", new Color(0.30f, 0.30f, 0.44f), Map);
            var sprites = new List<Sprite>();
            foreach (string name in Names)
                sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png"));
            return sprites.ToArray();
        }

        // ---------------------------------------------------------------- flat props

        static Sprite White() => EnsureSprite("UI/White", 8, 8, 8f, (u, v) => Color.white);
        static Sprite Disc() => EnsureSprite("UI/Disc", 128, 128, 128f, (u, v) => InCircle(u * 128f, v * 128f, 64f, 64f, 63f) ? Color.white : Color.clear);

        /// <summary>A soft round glow, bright in the middle and fading to nothing: lamplight, window light, a shadow.</summary>
        static Sprite Glow() => EnsureSprite("UI/SoftGlow", 128, 128, 128f, (u, v) =>
        {
            float d = Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
            float a = (1f - d) * (1f - d);
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>A flat rectangle: centre x, bottom y, width, height.</summary>
        static SpriteRenderer Box(Transform stage, float x, float bottom, float w, float h, Color colour, int order, float angle = 0f)
        {
            SpriteRenderer box = AddSprite(stage, "Box", White());
            box.transform.localPosition = new Vector3(x, bottom, 0f);
            box.transform.localScale = new Vector3(w, h, 1f);
            box.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            box.color = colour;
            box.sortingOrder = order;
            return box;
        }

        static SpriteRenderer Round(Transform stage, float x, float y, float rx, float ry, Color colour, int order)
        {
            SpriteRenderer disc = AddSprite(stage, "Disc", Disc());
            disc.transform.localPosition = new Vector3(x, y - ry, 0f);
            disc.transform.localScale = new Vector3(rx * 2f, ry * 2f, 1f);
            disc.color = colour;
            disc.sortingOrder = order;
            return disc;
        }

        /// <summary>A soft glow or shadow: centre x, y, radii, colour (its alpha is the strength).</summary>
        static SpriteRenderer Soft(Transform stage, float x, float y, float rx, float ry, Color colour, int order)
        {
            SpriteRenderer glow = AddSprite(stage, "Soft", Glow());
            glow.transform.localPosition = new Vector3(x, y - ry, 0f);
            glow.transform.localScale = new Vector3(rx * 2f, ry * 2f, 1f);
            glow.color = colour;
            glow.sortingOrder = order;
            return glow;
        }

        /// <summary>A soft shadow on the ground under someone or something standing at x.</summary>
        static void Shadow(Transform stage, float x, float width, int order) =>
            Soft(stage, x, 0.02f, width * 0.5f, 0.06f, new Color(0.12f, 0.08f, 0.08f, 0.45f), order);

        /// <summary>
        /// A rectangle covered in one of the world's surface textures (wallpaper, floorboards, brick, turf, the check of a
        /// tablecloth), tiled at the given size and tinted, so the pictures are made of the same stuff as the world.
        /// </summary>
        static SpriteRenderer Textured(Transform stage, string surface, float x, float bottom, float w, float h, Color tint, int order, float tile)
        {
            Texture2D texture = SurfaceKit.Texture(surface);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0f), texture.width / tile, 0, SpriteMeshType.FullRect);
            SpriteRenderer renderer = AddSprite(stage, surface, sprite);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(w, h);
            renderer.transform.localPosition = new Vector3(x, bottom, 0f);
            renderer.color = tint;
            renderer.sortingOrder = order;
            return renderer;
        }

        static void Canopy(Transform stage, float x, float y, float w, float h, Color colour, int variant, int order)
        {
            Color light = PaintKit.SceneLight;
            PaintKit.SceneLight = Color.white;
            PaintKit.AddCanopy(stage, "Canopy", new Vector3(x, y, 0f), w, h, colour, variant).sortingOrder = order;
            PaintKit.SceneLight = light;
        }

        static void Tuft(Transform stage, float x, float size, Color colour, int order)
        {
            Color light = PaintKit.SceneLight;
            PaintKit.SceneLight = Color.white;
            PaintKit.AddGrassTuft(stage, new Vector3(x, -0.02f, 0f), size, colour, x > 0f).sortingOrder = order;
            PaintKit.SceneLight = light;
        }

        static void Leaves(Transform stage, float x, float width, int variant, int order)
        {
            Color light = PaintKit.SceneLight;
            PaintKit.SceneLight = Color.white;
            PaintKit.AddLeafPile(stage, "Leaves", new Vector3(x, -0.03f, 0f), width, variant, Color.white).sortingOrder = order;
            PaintKit.SceneLight = light;
        }

        static CharacterKit.Rig Hare(Transform stage, float x, int order, bool facingLeft = false)
        {
            var holder = new GameObject("Hare").transform;
            holder.SetParent(stage, false);
            holder.localPosition = new Vector3(x, 0f, 0f);
            CharacterKit.Rig rig = CharacterKit.BuildHare(holder, order);
            if (facingLeft)
                rig.Root.localScale = new Vector3(-1f, 1f, 1f);
            CharacterKit.MakeChild(rig);
            Shadow(stage, x, 0.5f, order - 1);
            return rig;
        }

        static CharacterKit.Rig Fawn(Transform stage, float x, int order, bool facingLeft = true)
        {
            var holder = new GameObject("Fawn").transform;
            holder.SetParent(stage, false);
            holder.localPosition = new Vector3(x, 0f, 0f);
            CharacterKit.Rig rig = CharacterKit.BuildDeer(holder, order);
            if (facingLeft)
                rig.Root.localScale = new Vector3(-1f, 1f, 1f);
            CharacterKit.MakeChild(rig, 0.6f);
            Shadow(stage, x, 0.45f, order - 1);
            return rig;
        }

        static CharacterKit.Rig WrenAt(Transform stage, float x, int order, bool facingLeft = false)
        {
            var holder = new GameObject("Wren").transform;
            holder.SetParent(stage, false);
            holder.localPosition = new Vector3(x, 0f, 0f);
            CharacterKit.Rig rig = CharacterKit.BuildWren(holder, order);
            if (facingLeft)
                rig.Root.localScale = new Vector3(-1f, 1f, 1f);
            Shadow(stage, x, 0.55f, order - 1);
            return rig;
        }

        static readonly Color Grass = new Color(0.62f, 0.62f, 0.32f);
        static readonly Color WoodColour = new Color(0.50f, 0.34f, 0.22f);
        static readonly Color WoodDark = new Color(0.36f, 0.24f, 0.16f);
        static readonly Color Cloth = new Color(0.78f, 0.36f, 0.30f);
        static readonly Color Porcelain = new Color(0.95f, 0.93f, 0.88f);
        static readonly Color Maple = new Color(0.86f, 0.32f, 0.16f);
        static readonly Color MapleLight = new Color(0.94f, 0.55f, 0.18f);
        static readonly Color LampLight = new Color(1f, 0.82f, 0.52f);

        /// <summary>
        /// Wren's kitchen as a child remembers it: floorboards, check wallpaper over a panelled wainscot, the window on
        /// the hill with curtains and a plant on the sill, a shelf of jars, a little framed picture, and the warm glow of
        /// the lamp over the table, with a shaft of window light across the room.
        /// </summary>
        static void Kitchen(Transform s, bool rain)
        {
            Textured(s, "Floorboards", 0f, -1f, 12f, 1.2f, new Color(0.66f, 0.50f, 0.38f), 1, 1.1f);
            Textured(s, "WallpaperCheck", 0f, 0.2f, 12f, 3.6f, new Color(0.86f, 0.86f, 0.72f), 0, 0.9f);
            Textured(s, "Panels", 0f, 0.2f, 12f, 0.62f, new Color(0.74f, 0.62f, 0.46f), 1, 0.7f);
            Box(s, 0f, 0.8f, 12f, 0.05f, WoodColour, 2);
            Box(s, 0f, 0.18f, 12f, 0.08f, WoodDark, 2);

            // The window on the hill.
            const float wx = -1.6f;
            Box(s, wx, 1.36f, 1.42f, 1.2f, WoodColour, 2);
            Box(s, wx, 1.46f, 1.16f, 0.98f, rain ? new Color(0.56f, 0.62f, 0.72f) : new Color(0.96f, 0.72f, 0.52f), 3);
            // The hill fills the bottom of the window, with the maple a red dot on top.
            Box(s, wx, 1.46f, 1.16f, 0.16f, new Color(0.36f, 0.30f, 0.34f), 4);
            Round(s, wx, 1.62f, 0.5f, 0.16f, new Color(0.36f, 0.30f, 0.34f), 4);
            Round(s, wx + 0.08f, 1.82f, 0.07f, 0.06f, Maple, 4);
            Box(s, wx, 1.46f, 0.03f, 0.98f, WoodColour, 5);
            Box(s, wx, 1.95f, 1.16f, 0.03f, WoodColour, 5);
            if (rain)
                for (int i = 0; i < 9; i++)
                    Box(s, wx - 0.5f + i * 0.12f, 1.55f + (i % 3) * 0.22f, 0.012f, 0.16f, new Color(0.82f, 0.86f, 0.92f), 5, -10f);
            // Sill, plant pot and plant, curtains gathered either side.
            Box(s, wx, 1.3f, 1.6f, 0.07f, WoodDark, 6);
            Box(s, wx - 0.45f, 1.37f, 0.16f, 0.14f, new Color(0.70f, 0.38f, 0.26f), 7);
            Canopy(s, wx - 0.45f, 1.62f, 0.34f, 0.3f, new Color(0.42f, 0.56f, 0.32f), 1, 8);
            foreach (int side in new[] { -1, 1 })
            {
                float cx = wx + side * 0.72f;
                Textured(s, "Weave", cx, 1.1f, 0.34f, 1.42f, new Color(0.88f, 0.80f, 0.56f), 6, 0.4f);
                for (int f = 0; f < 3; f++)
                    Box(s, cx - 0.11f + f * 0.11f, 1.1f, 0.025f, 1.42f, new Color(0.70f, 0.62f, 0.42f), 7);
            }
            Box(s, wx, 2.54f, 1.9f, 0.04f, new Color(0.25f, 0.24f, 0.26f), 8);
            // Window light falling into the room.
            Soft(s, wx + 0.4f, 1.4f, 1.2f, 1.1f, new Color(1f, 0.96f, 0.86f, rain ? 0.12f : 0.22f), 9);

            // A shelf of jars and the tea tin; a small framed picture.
            Box(s, 1.9f, 1.62f, 1.3f, 0.05f, WoodDark, 3);
            Color[] jars = { new Color(0.86f, 0.80f, 0.62f), new Color(0.56f, 0.32f, 0.18f), new Color(0.24f, 0.36f, 0.30f), new Color(0.82f, 0.56f, 0.22f) };
            for (int i = 0; i < 4; i++)
            {
                float jx = 1.45f + i * 0.3f, jh = 0.16f + (i % 2) * 0.06f;
                Box(s, jx, 1.67f, 0.18f, jh, jars[i], 4);
                Box(s, jx, 1.67f + jh, 0.2f, 0.03f, new Color(0.78f, 0.62f, 0.30f), 5);
            }
            Box(s, 0.55f, 2.0f, 0.42f, 0.34f, WoodDark, 3);
            Box(s, 0.55f, 2.04f, 0.34f, 0.26f, new Color(0.62f, 0.72f, 0.60f), 4);
            Round(s, 0.6f, 2.14f, 0.06f, 0.05f, Maple, 5);

            // The lamp over the table, and the warm pool it makes.
            Box(s, 0.1f, 2.55f, 0.015f, 1.4f, new Color(0.2f, 0.2f, 0.22f), 6);
            Round(s, 0.1f, 2.62f, 0.26f, 0.1f, new Color(0.86f, 0.62f, 0.30f), 7);
            Soft(s, 0.1f, 2.0f, 1.6f, 1.4f, new Color(LampLight.r, LampLight.g, LampLight.b, 0.28f), 9);
        }

        /// <summary>Height of a table top: below a child's chest, so who sits behind it shows from the waist up.</summary>
        const float TableTop = 0.36f;

        /// <summary>
        /// Wren's table: a check cloth hanging most of the way down, the top's darker lip, turned legs showing below
        /// the cloth, and its shadow on the boards.
        /// </summary>
        static void Table(Transform s, float x, int order, float width = 2.4f)
        {
            Shadow(s, x, width * 1.05f, order - 2);
            foreach (float lx in new[] { -width * 0.42f, width * 0.42f })
            {
                Box(s, x + lx, 0f, 0.07f, 0.14f, WoodColour, order - 1);
                Round(s, x + lx, 0.13f, 0.06f, 0.04f, WoodColour, order - 1);
            }
            Box(s, x, TableTop - 0.07f, width + 0.08f, 0.07f, WoodDark, order);
            Textured(s, "Check", x, 0.12f, width - 0.02f, TableTop - 0.17f, Cloth, order, 0.22f);
            // The cloth's lit top edge and a shadowed hem.
            Box(s, x, TableTop - 0.07f, width - 0.02f, 0.02f, new Color(0.92f, 0.56f, 0.46f), order + 1);
            Box(s, x, 0.12f, width - 0.02f, 0.02f, new Color(0.52f, 0.22f, 0.18f), order + 1);
        }

        // ---------------------------------------------------------------- the seven pictures

        static void Photo(Transform s)
        {
            // Far hills, a field, the hilltop turf; the maple with its trunk; leaves on the grass.
            Round(s, -2.4f, 0.4f, 2.6f, 0.5f, new Color(0.84f, 0.64f, 0.52f), 0);
            Round(s, 2.6f, 0.35f, 2.4f, 0.4f, new Color(0.80f, 0.58f, 0.48f), 0);
            Textured(s, "Turf", 0f, -1f, 12f, 1.05f, Grass, 1, 0.8f);
            Shadow(s, 0.3f, 1.4f, 2);
            Color light = PaintKit.SceneLight;
            PaintKit.SceneLight = Color.white;
            PaintKit.AddTrunk(s, "Trunk", new Vector3(0.3f, -0.05f, 0f), 0.42f, 2.7f, new Color(0.36f, 0.24f, 0.18f)).sortingOrder = 2;
            PaintKit.SceneLight = light;
            Canopy(s, 0.3f, 2.9f, 4.4f, 2.4f, Maple, 1, 3);
            Canopy(s, -1.2f, 2.5f, 2.4f, 1.6f, MapleLight, 2, 4);
            Canopy(s, 1.8f, 2.5f, 2.4f, 1.6f, MapleLight, 0, 4);
            Leaves(s, 1.6f, 0.9f, 1, 5);
            Leaves(s, -1.0f, 0.7f, 3, 5);
            // The two of them, squinting; his hand on the narrator's sleeve.
            CharacterKit.Rig hare = Hare(s, -0.25f, 10);
            CharacterKit.Rig fawn = Fawn(s, 0.55f, 30);
            CharacterKit.Pose(fawn, "Torso/ArmFront", -50f);
            CharacterKit.Pose(hare, "Torso/Head", 4f);
            hare.Root.Find("Torso/Head/Lid").GetComponent<SpriteRenderer>().enabled = true;
            // Wren in the corner, holding the camera to her eye, seen from behind and to the side.
            CharacterKit.Rig wren = WrenAt(s, -2.15f, 50);
            CharacterKit.Pose(wren, "Body/WingFront", 70f);
            CharacterKit.Pose(wren, "Body/WingBack", 60f);
            Box(s, -1.83f, 0.66f, 0.2f, 0.14f, new Color(0.2f, 0.18f, 0.18f), 70);
            Round(s, -1.72f, 0.73f, 0.04f, 0.04f, new Color(0.5f, 0.6f, 0.7f), 71);
            for (int i = 0; i < 9; i++)
                Tuft(s, -3.1f + i * 0.78f, 0.28f + (i % 3) * 0.06f, new Color(0.56f, 0.58f, 0.28f), 80);
            // Low sun from the left.
            Soft(s, -3.2f, 2.2f, 2.2f, 1.8f, new Color(1f, 0.86f, 0.6f, 0.3f), 90);
        }

        static void Drawing(Transform s)
        {
            Kitchen(s, true);
            CharacterKit.Rig hare = Hare(s, -0.5f, 10);
            CharacterKit.Rig fawn = Fawn(s, 0.7f, 30);
            CharacterKit.Pose(fawn, "Torso/ArmFront", 60f);
            CharacterKit.Pose(fawn, "Torso/Head", -10f);
            CharacterKit.Pose(hare, "Torso/Head", -8f);
            Table(s, 0.1f, 60);
            // The drawing, propped up so it can be seen: a red tree, and a house with three yellow windows.
            const float t = TableTop;
            Box(s, 0.1f, t, 0.8f, 0.56f, new Color(0.97f, 0.95f, 0.88f), 65, 6f);
            Box(s, 0.25f, t + 0.08f, 0.03f, 0.2f, new Color(0.4f, 0.26f, 0.18f), 66, 6f);
            Round(s, 0.24f, t + 0.36f, 0.14f, 0.1f, Maple, 66);
            Box(s, -0.12f, t + 0.06f, 0.3f, 0.18f, new Color(0.62f, 0.5f, 0.42f), 66, 6f);
            for (int i = 0; i < 3; i++)
                Box(s, -0.21f + i * 0.09f, t + 0.12f, 0.05f, 0.06f, new Color(0.98f, 0.82f, 0.36f), 67, 6f);
            // The crayon box, the red worn down to a stub.
            Box(s, 0.86f, t, 0.3f, 0.06f, new Color(0.30f, 0.46f, 0.62f), 66);
            foreach ((float cx, float h, Color c) in new[] { (0.76f, 0.1f, new Color(0.20f, 0.50f, 0.30f)), (0.84f, 0.09f, new Color(0.94f, 0.76f, 0.20f)), (0.92f, 0.03f, Maple) })
                Box(s, cx, t + 0.06f, 0.035f, h, c, 65);
        }

        static void Leaf(Transform s)
        {
            Kitchen(s, false);
            CharacterKit.Rig hare = Hare(s, -1.2f, 10);
            CharacterKit.Rig wren = WrenAt(s, 0.1f, 30);
            CharacterKit.Rig fawn = Fawn(s, 1.3f, 40);
            CharacterKit.Pose(wren, "Body/WingFront", 80f);
            CharacterKit.Pose(wren, "Body/WingBack", 70f);
            CharacterKit.Pose(hare, "Torso/Head", -6f);
            CharacterKit.Pose(fawn, "Torso/Head", -12f);
            Table(s, 0.1f, 60);
            // The dictionary, open, and the leaf going in; two more leaves waiting their turn.
            Box(s, 0.45f, TableTop, 0.9f, 0.1f, new Color(0.40f, 0.34f, 0.46f), 64);
            Box(s, 0.45f, TableTop + 0.09f, 0.84f, 0.04f, new Color(0.96f, 0.93f, 0.84f), 65);
            Box(s, 0.45f, TableTop + 0.09f, 0.02f, 0.05f, new Color(0.7f, 0.66f, 0.58f), 66);
            Round(s, 0.62f, TableTop + 0.19f, 0.1f, 0.06f, MapleLight, 66);
            Round(s, -0.55f, TableTop + 0.03f, 0.09f, 0.04f, Maple, 64);
            Round(s, -0.35f, TableTop + 0.03f, 0.08f, 0.035f, new Color(0.92f, 0.70f, 0.24f), 64);
        }

        static void Stone(Transform s)
        {
            Box(s, 0f, 0.15f, 12f, 0.45f, new Color(0.54f, 0.66f, 0.66f), 1);
            // Glints and ripple lines on the water.
            for (int i = 0; i < 14; i++)
                Box(s, -3.2f + i * 0.5f + (i % 3) * 0.13f, 0.22f + (i % 4) * 0.05f, 0.22f + (i % 3) * 0.08f, 0.012f, new Color(0.80f, 0.88f, 0.88f, 0.8f), 2);
            Box(s, 0f, 0.42f, 12f, 0.03f, new Color(1f, 0.92f, 0.72f), 2);
            // Trees along the far bank.
            for (int i = 0; i < 9; i++)
                Canopy(s, -3f + i * 0.75f, 0.85f + (i % 3) * 0.06f, 0.9f, 0.85f,
                    i % 3 == 0 ? new Color(0.82f, 0.62f, 0.24f) : i % 3 == 1 ? new Color(0.88f, 0.5f, 0.2f) : new Color(0.66f, 0.6f, 0.3f), i, 0);
            Textured(s, "Turf", -3f, -1f, 4.2f, 1.06f, Grass, 3, 0.8f);
            Textured(s, "Gravel", 2.5f, -1f, 8f, 1.02f, new Color(0.66f, 0.60f, 0.50f), 2, 0.5f);
            // Reeds at the water's edge.
            for (int i = 0; i < 7; i++)
                Box(s, -1.2f + i * 0.06f, 0f, 0.018f, 0.35f + (i % 3) * 0.1f, new Color(0.46f, 0.50f, 0.26f), 4, (i - 3) * 3f);
            // The narrator mid-throw, low; the fawn watching with his own stone.
            CharacterKit.Rig hare = Hare(s, -0.9f, 10);
            CharacterKit.Pose(hare, "Torso", -14f);
            CharacterKit.Pose(hare, "Torso/ArmFront", -70f);
            CharacterKit.Pose(hare, "LegFront", 24f);
            CharacterKit.Pose(hare, "LegBack", -20f);
            CharacterKit.Rig fawn = Fawn(s, -2.0f, 30, false);
            CharacterKit.Pose(fawn, "Torso/ArmFront", 30f);
            // The stone, skipping, and its rings on the water.
            Round(s, 0.9f, 0.62f, 0.05f, 0.025f, new Color(0.5f, 0.5f, 0.5f), 20);
            foreach (float x in new[] { 1.4f, 2.1f, 2.6f })
                Round(s, x, 0.43f, 0.16f - (x - 1.4f) * 0.06f, 0.025f, new Color(0.86f, 0.92f, 0.92f), 5);
            for (int i = 0; i < 6; i++)
                Tuft(s, -3.2f + i * 0.45f, 0.24f, new Color(0.56f, 0.58f, 0.28f), 80);
            Soft(s, 2.6f, 2.4f, 2.6f, 1.6f, new Color(1f, 0.9f, 0.66f, 0.28f), 90);
        }

        /// <summary>A house on the old street: planked walls, a roof with a dark eave, a door, windows with panes.</summary>
        static void StreetHouse(Transform s, float x, float w, float h, Color wall, int order)
        {
            Textured(s, "Planks", x, 0.1f, w, h, wall, order, 1.6f);
            Color roof = new Color(0.50f, 0.22f, 0.16f);
            Box(s, x, 0.1f + h, w + 0.2f, 0.5f, roof, order);
            Box(s, x, 0.1f + h, w + 0.24f, 0.05f, new Color(0.18f, 0.12f, 0.11f), order + 1);
            Box(s, x - w * 0.18f, 0.1f, 0.4f, 0.8f, new Color(0.30f, 0.21f, 0.17f), order + 1);
            foreach (float wx in new[] { x + w * 0.2f, x - w * 0.36f })
            {
                Box(s, wx, 0.1f + h * 0.55f, 0.46f, 0.42f, new Color(0.84f, 0.86f, 0.84f), order + 1);
                Box(s, wx, 0.1f + h * 0.55f + 0.03f, 0.4f, 0.36f, new Color(0.58f, 0.66f, 0.74f), order + 2);
                Box(s, wx, 0.1f + h * 0.55f + 0.03f, 0.02f, 0.36f, new Color(0.84f, 0.86f, 0.84f), order + 3);
            }
        }

        static void BusStop(Transform s)
        {
            Textured(s, "Paving", 0f, -1f, 12f, 1.05f, new Color(0.58f, 0.57f, 0.55f), 1, 0.7f);
            Box(s, 0f, 0.05f, 12f, 0.04f, new Color(0.40f, 0.40f, 0.40f), 2);
            // The street behind, houses and a garden wall, not blank blocks.
            StreetHouse(s, -3.2f, 3.2f, 1.9f, new Color(0.88f, 0.80f, 0.66f), 1);
            StreetHouse(s, 2.9f, 2.8f, 1.7f, new Color(0.62f, 0.68f, 0.56f), 1);
            Textured(s, "Brick", -0.2f, 0.1f, 2.6f, 0.55f, new Color(0.62f, 0.42f, 0.34f), 1, 0.6f);
            Canopy(s, -0.2f, 1.1f, 2f, 1.1f, new Color(0.82f, 0.56f, 0.22f), 2, 1);
            // The sign on its pole, and the empty street behind where someone did not come.
            Box(s, 1.6f, 0f, 0.05f, 2.2f, new Color(0.25f, 0.25f, 0.28f), 3);
            // A bus-stop flag: a green plate with a small white bus on it.
            Box(s, 1.6f, 1.9f, 0.5f, 0.4f, new Color(0.22f, 0.46f, 0.34f), 4);
            Box(s, 1.6f, 2.0f, 0.3f, 0.16f, Porcelain, 5);
            Round(s, 1.52f, 2.0f, 0.03f, 0.03f, new Color(0.22f, 0.46f, 0.34f), 6);
            Round(s, 1.68f, 2.0f, 0.03f, 0.03f, new Color(0.22f, 0.46f, 0.34f), 6);
            Box(s, 1.6f, 2.1f, 0.24f, 0.04f, new Color(0.22f, 0.46f, 0.34f), 6);
            CharacterKit.Rig hare = Hare(s, -0.4f, 10);
            CharacterKit.Pose(hare, "Torso/Head", 8f);
            CharacterKit.Pose(hare, "Torso/ArmFront", 25f);
            // A suitcase beside the narrator, with a strap and a label.
            Shadow(s, -1.05f, 0.6f, 29);
            Box(s, -1.05f, 0f, 0.5f, 0.38f, new Color(0.46f, 0.30f, 0.22f), 30);
            Box(s, -1.05f, 0f, 0.05f, 0.38f, new Color(0.30f, 0.20f, 0.16f), 31);
            Box(s, -0.92f, 0.2f, 0.08f, 0.1f, Porcelain, 31);
            Box(s, -1.05f, 0.38f, 0.16f, 0.06f, new Color(0.3f, 0.2f, 0.16f), 30);
            // Wren, holding out the tin.
            CharacterKit.Rig wren = WrenAt(s, 0.75f, 40, true);
            CharacterKit.Pose(wren, "Body/WingFront", 70f);
            Box(s, 0.38f, 0.58f, 0.16f, 0.2f, new Color(0.24f, 0.36f, 0.30f), 60);
            Box(s, 0.38f, 0.76f, 0.17f, 0.03f, new Color(0.86f, 0.74f, 0.4f), 61);
            // A grey morning.
            Soft(s, 0f, 2.6f, 4f, 1.4f, new Color(0.92f, 0.94f, 0.98f, 0.25f), 90);
        }

        static void Tea(Transform s)
        {
            Kitchen(s, false);
            // Wren at the counter by the noisy kettle, steam rising; the children at the table with two cups.
            Textured(s, "Tiles", 2f, 0.9f, 1.7f, 0.6f, new Color(0.86f, 0.90f, 0.86f), 2, 0.3f);
            Box(s, 2f, 0f, 1.6f, 0.9f, new Color(0.52f, 0.62f, 0.56f), 2);
            for (int i = 0; i < 2; i++)
            {
                float dx = 2f - 0.4f + i * 0.8f;
                Box(s, dx, 0.12f, 0.7f, 0.66f, new Color(0.46f, 0.56f, 0.50f), 3);
                Round(s, dx + (i == 0 ? 0.25f : -0.25f), 0.48f, 0.03f, 0.03f, new Color(0.78f, 0.62f, 0.30f), 4);
            }
            Box(s, 2f, 0.9f, 1.7f, 0.06f, new Color(0.70f, 0.64f, 0.54f), 3);
            Shadow(s, 2.2f, 0.5f, 69);
            Round(s, 2.2f, 1.1f, 0.2f, 0.17f, new Color(0.70f, 0.22f, 0.18f), 70);
            for (int i = 0; i < 3; i++)
                Soft(s, 2.1f + i * 0.08f, 1.45f + i * 0.22f, 0.12f + i * 0.04f, 0.1f + i * 0.03f, new Color(1f, 1f, 1f, 0.5f), 71);
            CharacterKit.Rig wren = WrenAt(s, 1.5f, 40);
            CharacterKit.Pose(wren, "Body/WingFront", 50f);
            CharacterKit.Rig hare = Hare(s, -1.2f, 10);
            CharacterKit.Rig fawn = Fawn(s, 0.2f, 20);
            CharacterKit.Pose(hare, "Torso/Head", 6f);
            Table(s, -0.5f, 60);
            foreach (float x in new[] { -0.9f, -0.1f })
            {
                Box(s, x, TableTop, 0.26f, 0.02f, Porcelain, 63);
                Box(s, x, TableTop + 0.02f, 0.2f, 0.16f, Porcelain, 64);
                Box(s, x, TableTop + 0.16f, 0.16f, 0.025f, new Color(0.62f, 0.40f, 0.20f), 65);
                Round(s, x + 0.13f, TableTop + 0.1f, 0.04f, 0.05f, Porcelain, 63);
                Soft(s, x, TableTop + 0.32f, 0.06f, 0.1f, new Color(1f, 1f, 1f, 0.45f), 66);
            }
        }

        static void Map(Transform s)
        {
            // Night, the bedroom floor, a lamp; the two of them kneeling over a poster turned over.
            // The room sits higher in the frame than the other pictures, so the floor and poster both show.
            var room = new GameObject("Room").transform;
            room.SetParent(s, false);
            room.localPosition = new Vector3(0f, 0.55f, 0f);
            s = room;
            Textured(s, "Floorboards", 0f, -1.6f, 12f, 1.9f, new Color(0.50f, 0.38f, 0.32f), 1, 1.1f);
            Textured(s, "Wallpaper", 0f, 0.3f, 12f, 3f, new Color(0.46f, 0.44f, 0.58f), 0, 0.9f);
            Box(s, 0f, 0.28f, 12f, 0.08f, new Color(0.28f, 0.22f, 0.20f), 1);
            // The end of the bed, a rug under the poster, the lamp on the floor and its glow.
            Textured(s, "Check", -2.6f, 0.3f, 1.4f, 0.5f, new Color(0.62f, 0.36f, 0.30f), 2, 0.25f);
            Box(s, -1.88f, 0.3f, 0.05f, 0.75f, new Color(0.30f, 0.34f, 0.32f), 3);
            Textured(s, "Weave", 0f, -0.42f, 3.8f, 0.35f, new Color(0.70f, 0.48f, 0.30f), 2, 0.3f);
            Soft(s, 2.2f, 1.3f, 1.4f, 1.2f, new Color(LampLight.r, LampLight.g, LampLight.b, 0.35f), 2);
            Box(s, 2.2f, 0.3f, 0.06f, 0.8f, new Color(0.2f, 0.2f, 0.22f), 3);
            Box(s, 2.2f, 0.3f, 0.3f, 0.04f, new Color(0.2f, 0.2f, 0.22f), 3);
            Round(s, 2.2f, 1.18f, 0.22f, 0.14f, new Color(1f, 0.86f, 0.56f), 4);
            Soft(s, 0.6f, 0.4f, 2.6f, 1.1f, new Color(LampLight.r, LampLight.g, LampLight.b, 0.2f), 70);
            CharacterKit.Rig hare = Hare(s, -0.9f, 10);
            CharacterKit.Rig fawn = Fawn(s, 0.9f, 30);
            // Kneeling: set lower, so the poster in front hides their legs, leaning in over it.
            foreach (CharacterKit.Rig child in new[] { hare, fawn })
            {
                child.Root.localPosition = new Vector3(0f, -0.12f, 0f);
                CharacterKit.Pose(child, "Torso", -16f);
                CharacterKit.Pose(child, "Torso/ArmFront", -55f);
                CharacterKit.Pose(child, "Torso/Head", -10f);
            }
            // The poster on the floor in front of them: roads in pencil, one very large tree.
            Color pencil = new Color(0.32f, 0.32f, 0.36f);
            Box(s, 0f, -0.2f, 3.2f, 0.52f, new Color(0.96f, 0.93f, 0.84f), 60, 1f);
            Box(s, -0.6f, 0.02f, 1.4f, 0.014f, pencil, 61);
            Box(s, -0.9f, -0.12f, 0.014f, 0.3f, pencil, 61);
            Box(s, -0.2f, -0.12f, 0.014f, 0.18f, pencil, 61);
            Box(s, -1.3f, -0.06f, 0.14f, 0.1f, new Color(0.84f, 0.24f, 0.2f), 61);
            Box(s, 0.95f, -0.12f, 0.06f, 0.16f, new Color(0.40f, 0.26f, 0.18f), 61);
            Round(s, 0.97f, 0.12f, 0.36f, 0.14f, Maple, 62);
        }

        // ---------------------------------------------------------------- rendering

        static void Stage(string name, Color background, Action<Transform> compose)
        {
            string path = $"{Folder}/{name}.png";
            if (File.Exists(path))
                return;
            Directory.CreateDirectory(Folder);

            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var stage = new GameObject("Stage");
                SceneManager.MoveGameObjectToScene(stage, scene);
                compose(stage.transform);

                var cameraObject = new GameObject("Camera");
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.AddComponent<Camera>();
                camera.scene = scene;
                camera.orthographic = true;
                camera.orthographicSize = 1.5f;
                camera.transform.position = new Vector3(0f, 1.3f, -10f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = background;

                var target = new RenderTexture(Width, Height, 24);
                camera.targetTexture = target;
                // Characters stand in the memory's own light, like the world's: warm at the head, darker and a little
                // rosy at the feet. Each rig is told where its feet are once it is posed and scaled.
                Shader.SetGlobalColor("_CharHead", new Color(1.04f, 1.0f, 0.95f));
                Shader.SetGlobalColor("_CharFoot", new Color(0.78f, 0.70f, 0.72f));
                Shader.SetGlobalFloat("_CharMood", 1f);
                Shader.SetGlobalFloat("_CharLamp", 0f);
                foreach (Leaving.World.CharacterLight light in stage.GetComponentsInChildren<Leaving.World.CharacterLight>(true))
                {
                    light.Height = 1.6f;
                    light.enabled = false;
                    light.enabled = true;
                }
                camera.Render();
                // The open scene sets its own mood again when it next enables; until then, draw characters plain.
                Shader.SetGlobalFloat("_CharMood", 0f);
                RenderTexture.active = target;
                var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                RenderTexture.active = null;
                camera.targetTexture = null;
                Grade(texture);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                target.Release();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        /// <summary>A soft, warm grade with a gentle vignette, like an old print.</summary>
        static void Grade(Texture2D texture)
        {
            Color[] pixels = texture.GetPixels();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float dx = x / (float)Width - 0.5f, dy = y / (float)Height - 0.5f;
                    float vignette = 1f - Ramp(0.25f, 0.75f, Mathf.Sqrt(dx * dx * 1.2f + dy * dy * 1.6f)) * 0.35f;
                    Color c = pixels[y * Width + x];
                    float grey = c.grayscale;
                    c = Color.Lerp(c, new Color(grey * 1.05f, grey * 0.95f, grey * 0.8f), 0.25f) * vignette;
                    c.a = 1f;
                    pixels[y * Width + x] = c;
                }
            texture.SetPixels(pixels);
            texture.Apply();
        }
    }
}
