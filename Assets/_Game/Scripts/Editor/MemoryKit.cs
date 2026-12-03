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

        static void Canopy(Transform stage, float x, float y, float w, float h, Color colour, int variant, int order)
        {
            Color light = PaintKit.SceneLight;
            PaintKit.SceneLight = Color.white;
            PaintKit.AddCanopy(stage, "Canopy", new Vector3(x, y, 0f), w, h, colour, variant).sortingOrder = order;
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
            return rig;
        }

        static readonly Color Grass = new Color(0.62f, 0.62f, 0.32f);
        static readonly Color WoodColour = new Color(0.50f, 0.34f, 0.22f);
        static readonly Color Cloth = new Color(0.78f, 0.36f, 0.30f);
        static readonly Color Porcelain = new Color(0.95f, 0.93f, 0.88f);
        static readonly Color Maple = new Color(0.86f, 0.32f, 0.16f);
        static readonly Color MapleLight = new Color(0.94f, 0.55f, 0.18f);

        static void Kitchen(Transform s, bool rain)
        {
            Box(s, 0f, -1f, 12f, 1.2f, new Color(0.56f, 0.48f, 0.40f), 1);
            // The window on the hill.
            Box(s, -1.6f, 1.4f, 1.3f, 1.1f, WoodColour, 2);
            Box(s, -1.6f, 1.46f, 1.16f, 0.98f, rain ? new Color(0.56f, 0.62f, 0.72f) : new Color(0.96f, 0.72f, 0.52f), 3);
            // The hill fills the bottom of the window, with the maple a red dot on top.
            Box(s, -1.6f, 1.46f, 1.16f, 0.16f, new Color(0.36f, 0.30f, 0.34f), 4);
            Round(s, -1.6f, 1.62f, 0.5f, 0.16f, new Color(0.36f, 0.30f, 0.34f), 4);
            Round(s, -1.52f, 1.82f, 0.07f, 0.06f, Maple, 4);
            Box(s, -1.6f, 1.46f, 0.03f, 0.98f, WoodColour, 5);
            if (rain)
                for (int i = 0; i < 9; i++)
                    Box(s, -2.1f + i * 0.12f, 1.55f + (i % 3) * 0.22f, 0.012f, 0.16f, new Color(0.82f, 0.86f, 0.92f), 5, -10f);
        }

        /// <summary>Height of a table top: below a child's chest, so who sits behind it shows from the waist up.</summary>
        const float TableTop = 0.36f;

        static void Table(Transform s, float x, int order, float width = 2.4f)
        {
            Box(s, x, TableTop - 0.06f, width, 0.06f, WoodColour, order);
            Box(s, x, 0f, width - 0.1f, TableTop - 0.06f, Cloth, order);
            int stripes = Mathf.RoundToInt(width / 0.4f);
            for (int i = 0; i < stripes; i++)
                Box(s, x - width * 0.5f + 0.2f + i * 0.4f, 0.04f, 0.16f, TableTop - 0.14f, new Color(0.86f, 0.46f, 0.38f), order + 1);
        }

        // ---------------------------------------------------------------- the seven pictures

        static void Photo(Transform s)
        {
            Box(s, 0f, -1f, 12f, 1.05f, Grass, 1);
            Box(s, 0.3f, 0f, 0.36f, 2.6f, new Color(0.36f, 0.24f, 0.18f), 2);
            Canopy(s, 0.3f, 2.9f, 4.4f, 2.4f, Maple, 1, 3);
            Canopy(s, -1.2f, 2.5f, 2.4f, 1.6f, MapleLight, 2, 4);
            Canopy(s, 1.8f, 2.5f, 2.4f, 1.6f, MapleLight, 0, 4);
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
            Box(s, 0.62f, t, 0.18f, 0.04f, new Color(0.84f, 0.24f, 0.2f), 66, 20f);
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
            // The dictionary, open, and the leaf going in.
            Box(s, 0.45f, TableTop, 0.9f, 0.1f, new Color(0.40f, 0.34f, 0.46f), 64);
            Box(s, 0.45f, TableTop + 0.09f, 0.84f, 0.04f, new Color(0.96f, 0.93f, 0.84f), 65);
            Box(s, 0.45f, TableTop + 0.09f, 0.02f, 0.05f, new Color(0.7f, 0.66f, 0.58f), 66);
            Round(s, 0.62f, TableTop + 0.19f, 0.1f, 0.06f, MapleLight, 66);
        }

        static void Stone(Transform s)
        {
            Box(s, 0f, 0.15f, 12f, 0.45f, new Color(0.54f, 0.66f, 0.66f), 1);
            Box(s, 0f, 0.42f, 12f, 0.03f, new Color(1f, 0.92f, 0.72f), 2);
            // Trees along the far bank.
            for (int i = 0; i < 9; i++)
                Canopy(s, -3f + i * 0.75f, 0.85f + (i % 3) * 0.06f, 0.9f, 0.85f,
                    i % 3 == 0 ? new Color(0.82f, 0.62f, 0.24f) : i % 3 == 1 ? new Color(0.88f, 0.5f, 0.2f) : new Color(0.66f, 0.6f, 0.3f), i, 0);
            Box(s, -3f, -1f, 4.2f, 1.06f, Grass, 3);
            Box(s, 2.5f, -1f, 8f, 1.02f, new Color(0.62f, 0.56f, 0.46f), 2);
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
        }

        static void BusStop(Transform s)
        {
            Box(s, 0f, -1f, 12f, 1.05f, new Color(0.56f, 0.55f, 0.54f), 1);
            Box(s, 0f, 0.05f, 12f, 0.04f, new Color(0.40f, 0.40f, 0.40f), 2);
            Box(s, -3f, 0.1f, 4f, 2.4f, new Color(0.66f, 0.62f, 0.58f), 1);
            Box(s, 2.6f, 0.1f, 3f, 2f, new Color(0.62f, 0.52f, 0.46f), 1);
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
            // A suitcase beside the narrator.
            Box(s, -1.05f, 0f, 0.5f, 0.38f, new Color(0.46f, 0.30f, 0.22f), 30);
            Box(s, -1.05f, 0.38f, 0.16f, 0.06f, new Color(0.3f, 0.2f, 0.16f), 30);
            // Wren, holding out the tin.
            CharacterKit.Rig wren = WrenAt(s, 0.75f, 40, true);
            CharacterKit.Pose(wren, "Body/WingFront", 70f);
            Box(s, 0.38f, 0.58f, 0.16f, 0.2f, new Color(0.24f, 0.36f, 0.30f), 60);
            Box(s, 0.38f, 0.76f, 0.17f, 0.03f, new Color(0.86f, 0.74f, 0.4f), 61);
        }

        static void Tea(Transform s)
        {
            Kitchen(s, false);
            // Wren at the counter by the noisy kettle, steam rising; the children at the table with two cups.
            Box(s, 2f, 0f, 1.6f, 0.9f, new Color(0.52f, 0.62f, 0.56f), 2);
            Box(s, 2f, 0.9f, 1.7f, 0.06f, new Color(0.70f, 0.64f, 0.54f), 3);
            Round(s, 2.2f, 1.1f, 0.2f, 0.17f, new Color(0.70f, 0.22f, 0.18f), 70);
            for (int i = 0; i < 3; i++)
                Round(s, 2.1f + i * 0.08f, 1.45f + i * 0.2f, 0.08f + i * 0.03f, 0.06f + i * 0.02f, new Color(1f, 1f, 1f, 0.5f), 71);
            CharacterKit.Rig wren = WrenAt(s, 1.5f, 40);
            CharacterKit.Pose(wren, "Body/WingFront", 50f);
            CharacterKit.Rig hare = Hare(s, -1.2f, 10);
            CharacterKit.Rig fawn = Fawn(s, 0.2f, 20);
            CharacterKit.Pose(hare, "Torso/Head", 6f);
            Table(s, -0.5f, 60);
            foreach (float x in new[] { -0.9f, -0.1f })
            {
                Box(s, x, TableTop, 0.2f, 0.16f, Porcelain, 64);
                Box(s, x, TableTop + 0.14f, 0.16f, 0.025f, new Color(0.62f, 0.40f, 0.20f), 65);
                Round(s, x + 0.13f, TableTop + 0.08f, 0.04f, 0.05f, Porcelain, 63);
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
            Box(s, 0f, -1.6f, 12f, 1.9f, new Color(0.40f, 0.30f, 0.26f), 1);
            Box(s, 0f, 0.3f, 12f, 3f, new Color(0.36f, 0.34f, 0.46f), 0);
            Round(s, 2.2f, 1.2f, 0.9f, 0.9f, new Color(1f, 0.84f, 0.5f, 0.35f), 2);
            Box(s, 2.2f, 0.3f, 0.06f, 0.8f, new Color(0.2f, 0.2f, 0.22f), 3);
            Round(s, 2.2f, 1.18f, 0.22f, 0.14f, new Color(1f, 0.86f, 0.56f), 4);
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
                // Memories are drawn plain, whatever mood the open scene has set for its characters.
                Shader.SetGlobalFloat("_CharMood", 0f);
                Shader.SetGlobalFloat("_CharLamp", 0f);
                camera.Render();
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
