using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.LeafCatching;
using Leaving.Player;
using Leaving.UI;
using Leaving.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Builds the greybox Chapter 1 scene (the hill and the bedroom at home) and the leaf-catching test scene
    /// from code. Rebuilding a scene replaces the scene file.
    /// </summary>
    public static class Chapter1SceneBuilder
    {
        const string Chapter1ScenePath = Root + "/Scenes/Chapter1.unity";
        const string TestScenePath = Root + "/Scenes/Tests/LeafCatching_Test.unity";

        // Hill profile: a flat hilltop around the tree with slopes on both sides.
        internal const float PlateauY = 3f;
        const float PlateauMinX = -4f;
        const float PlateauMaxX = 10f;
        internal const float TreeX = 5.5f;

        // Depth of the hilltop behind the walking plane. Past it the ground drops away to the valley.
        const float HillFarZ = 4.5f;
        const float HouseX = -45f, HouseZ = 200f;
        // The bedroom, far enough from the hill that nothing overlaps while editing.
        const float BedroomX = 1000f;

        [MenuItem("Leaving/Build/Chapter 1 Scene")]
        public static void BuildChapter1()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();
            BuildHillLighting();

            var areas = new GameObject("Areas");
            Area hill = AddArea(areas.transform, "Hill", "The hill", 0f, -14f, 14f);
            Area bedroom = AddBedroom(areas.transform, BedroomX, "Ch1", new Color(0.95f, 0.55f, 0.30f));
            Area street = StreetKit.AddStreet(areas.transform, 2000f, 1, "Ch1");
            float groundY = BuildEnvironment(hill.transform);
            BuildInteractables(hill.transform, groundY);

            ChapterRig rig = BuildChapterRig(input, "Chapter1", StreetKit.StartPosition(street),
                new[] { street, hill, bedroom }, street, "Chapter2", string.Empty);

            // Leaf-catching under the maple. It sits outside the areas so its pool is ready from the start.
            LeafCatchingMinigame minigame = BuildLeafCatching(TreeX - 2f, groundY, rig.Player.CatchZone, input);
            Set(rig.Controller, "minigame", minigame);
            Set(rig.Controller, "config", EnsureLeafConfigs().Chapter1);
            BuildLeafHud(rig.Canvas.transform, minigame);
            // The fader was added before the leaf HUD; it must stay on top of it.
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();

            // Home is down the left slope, towards the house in the valley.
            StreetKit.Connect(rig.Areas, street, bedroom, hill, -11.5f, -13f, HillHeight(-13f), "Take the bus to the hill");
            AddEstablishingShot(new Vector3(2004f, 5f, -22f), new Vector3(6f, 0f, 0f), rig.Player.Movement);

            AudioKit.AddAmbience(hill.transform, AudioKit.Wind(), 0.45f);
            AudioKit.AddAmbience(bedroom.transform, AudioKit.Room(), 0.4f);
            AudioKit.AddMusic(rig, AudioKit.MusicHill(), 0.3f);

            CharacterKit.TintCharacters(new Color(1f, 0.93f, 0.84f));
            FinishScene(scene, Chapter1ScenePath);
            AddToBuildSettings(Chapter1ScenePath, true);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Leaving/Build/Leaf Catching Test Scene")]
        public static void BuildLeafCatchingTest()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();
            BuildHillLighting();
            float groundY = BuildEnvironment(null);

            PlayerRig rig = BuildPlayer(input, new Vector3(2f, HillHeight(2f), 0f));
            BuildCamera(rig.CameraTarget);

            var systems = new GameObject("Chapter");
            var chapter = systems.AddComponent<ChapterState>();
            var controller = systems.AddComponent<MinigameController>();
            LeafCatchingMinigame minigame = BuildLeafCatching(TreeX - 2f, groundY, rig.CatchZone, input);
            Set(controller, "minigame", minigame);
            Set(controller, "config", EnsureLeafConfigs().TestQuick);
            Set(controller, "chapter", chapter);

            Canvas canvas = BuildCanvas();
            BuildLeafHud(canvas.transform, minigame);
            // The chapter scenes get their event system from the Yarn dialogue prefab.
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var runner = systems.AddComponent<MinigameTestRunner>();
            Set(runner, "controller", controller);

            FinishScene(scene, TestScenePath);
            AddToBuildSettings(TestScenePath, false);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- scene pieces

        // Low sunset light coming from the sun in the backdrop, towards the camera.
        internal static void BuildHillLighting() =>
            BuildLighting(EnsureSkyMaterial("Sky", PaintSky), new Color(0.78f, 0.66f, 0.58f),
                new Color(1f, 0.74f, 0.48f), 1.5f, new Vector3(16f, 188f, 0f));

        /// <summary>Every leaf-catching config, ensured together so none goes missing when one scene is rebuilt.</summary>
        static (LeafCatchingConfig Chapter1, LeafCatchingConfig TestQuick) EnsureLeafConfigs()
        {
            LeafCatchingConfig chapter1 = EnsureLeafConfig("LeafCatching_Ch1", c => { });
            EnsureChapter3LeafConfig();
            LeafCatchingConfig quick = EnsureLeafConfig("LeafCatching_TestQuick", c =>
            {
                c.targetCount = 3;
                c.timeLimit = 12f;
            });
            return (chapter1, quick);
        }

        /// <returns>Height of the flat hilltop.</returns>
        internal static float BuildEnvironment(Transform parent)
        {
            var environment = new GameObject("Environment");
            environment.transform.SetParent(parent, false);

            var hill = new GameObject("Hill");
            hill.transform.SetParent(environment.transform);
            Mesh hillMesh = EnsureHillMesh();
            AddSectionDepth(hillMesh);
            hill.AddComponent<MeshFilter>().sharedMesh = hillMesh;
            hill.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass)),
                EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth))
            };
            hill.AddComponent<MeshCollider>().sharedMesh = hillMesh;
            hill.isStatic = true;

            // Maple tree, set back from the walking plane.
            AddMaple(environment.transform, new Vector3(TreeX, PlateauY, 2.2f));

            Material stone = EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f));
            AddPrimitive(environment.transform, "Stone", PrimitiveType.Sphere,
                new Vector3(-1.5f, PlateauY + 0.1f, 1f), new Vector3(1.2f, 0.5f, 0.9f), stone);

            BuildBackdrop(environment.transform);

            return PlateauY;
        }

        /// <summary>
        /// The view from the hill: a valley with a river, an autumn forest and a house,
        /// distant hills, and the sun setting behind them.
        /// </summary>
        static void BuildBackdrop(Transform environment)
        {
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(environment);

            AddMesh(backdrop.transform, "Valley", EnsureValleyMesh(), Vector3.zero, Vector3.one,
                EnsureMaterial("ValleyField", new Color(0.66f, 0.56f, 0.27f)));
            AddMesh(backdrop.transform, "River", EnsureRiverMesh(), Vector3.zero, Vector3.one,
                EnsureWaterMaterial("RiverValley", new Color(0.92f, 0.70f, 0.52f), new Color(1f, 0.84f, 0.62f),
                    new Color(0.80f, 0.60f, 0.44f), new Color(0.3f, 0.3f, 0.3f), 1f, 150f, 450f, 0f));

            // Distant hills. The sun sits behind them.
            Material hillFar = EnsureMaterial("DistantHillFar", new Color(0.62f, 0.46f, 0.46f));
            Material hillNear = EnsureMaterial("DistantHillNear", new Color(0.50f, 0.36f, 0.34f));
            AddPrimitive(backdrop.transform, "DistantHill1", PrimitiveType.Sphere, new Vector3(-420f, -10f, 520f), new Vector3(520f, 80f, 120f), hillFar);
            AddPrimitive(backdrop.transform, "DistantHill2", PrimitiveType.Sphere, new Vector3(-120f, -10f, 560f), new Vector3(460f, 110f, 120f), hillFar);
            AddPrimitive(backdrop.transform, "DistantHill3", PrimitiveType.Sphere, new Vector3(260f, -10f, 540f), new Vector3(520f, 90f, 120f), hillFar);
            AddPrimitive(backdrop.transform, "DistantHill4", PrimitiveType.Sphere, new Vector3(560f, -10f, 500f), new Vector3(420f, 70f, 120f), hillNear);
            AddPrimitive(backdrop.transform, "DistantHill5", PrimitiveType.Sphere, new Vector3(-600f, -10f, 480f), new Vector3(420f, 76f, 120f), hillNear);
            AddPrimitive(backdrop.transform, "DistantHill6", PrimitiveType.Sphere, new Vector3(60f, -10f, 470f), new Vector3(300f, 44f, 100f), hillNear);

            // Setting sun: a disc and a soft glow, both sprites so they stay bright and unlit.
            const float sunX = 130f, sunY = 46f, sunZ = 900f;
            AddBackdropSprite(backdrop.transform, "SunGlow", EnsureSprite("Background/SunGlow", 256, 256, 100f, PaintSunGlow),
                new Vector3(sunX, sunY, sunZ + 1f), 140f, -20);
            AddBackdropSprite(backdrop.transform, "Sun", EnsureSprite("Background/Sun", 256, 256, 100f, PaintSunDisc),
                new Vector3(sunX, sunY, sunZ), 17f, -19);

            BuildHouse(backdrop.transform);
            BuildForest(backdrop.transform);
        }

        static void BuildHouse(Transform backdrop)
        {
            var house = new GameObject("House");
            house.transform.SetParent(backdrop);
            house.transform.SetPositionAndRotation(new Vector3(HouseX, ValleyHeight(HouseZ), HouseZ), Quaternion.Euler(0f, -18f, 0f));

            Material wall = EnsureMaterial("HouseWall", new Color(0.88f, 0.80f, 0.66f));
            Material roof = EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f));
            Material dark = EnsureMaterial("HouseDark", new Color(0.30f, 0.21f, 0.17f));
            Material glow = EnsureUnlitMaterial("WindowGlow", new Color(1f, 0.84f, 0.45f));

            AddPrimitive(house.transform, "Walls", PrimitiveType.Cube, new Vector3(0f, 4f, 0f), new Vector3(16f, 8f, 11f), wall);
            AddMesh(house.transform, "Roof", EnsureRoofMesh(), new Vector3(0f, 8f, 0f), new Vector3(18f, 5f, 12.5f), roof);
            AddPrimitive(house.transform, "Chimney", PrimitiveType.Cube, new Vector3(4.5f, 11f, 1f), new Vector3(1.6f, 4f, 1.6f), dark);
            AddPrimitive(house.transform, "Door", PrimitiveType.Cube, new Vector3(-0.3f, 2f, -5.55f), new Vector3(2f, 4f, 0.2f), dark);
            AddPrimitive(house.transform, "WindowLeft", PrimitiveType.Cube, new Vector3(-4.6f, 4.6f, -5.55f), new Vector3(2.4f, 2.6f, 0.2f), glow);
            AddPrimitive(house.transform, "WindowRight", PrimitiveType.Cube, new Vector3(4.2f, 4.6f, -5.55f), new Vector3(2.4f, 2.6f, 0.2f), glow);
        }

        static void BuildForest(Transform backdrop)
        {
            var forest = new GameObject("Forest");
            forest.transform.SetParent(backdrop);

            Material gold = EnsureMaterial("ForestGold", new Color(0.93f, 0.70f, 0.22f));
            Material orange = EnsureMaterial("ForestOrange", new Color(0.88f, 0.50f, 0.17f));
            Material amber = EnsureMaterial("ForestAmber", new Color(0.80f, 0.60f, 0.22f));
            Material rust = EnsureMaterial("ForestRust", new Color(0.70f, 0.32f, 0.15f));
            Material pine = EnsureMaterial("ForestPine", new Color(0.32f, 0.38f, 0.22f));
            // Mostly gold, with a few evergreens for contrast.
            Material[] foliage = { gold, gold, gold, orange, orange, amber, amber, rust, pine };

            // Fixed seed, so every rebuild gives the same forest.
            var random = new System.Random(7);
            float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            const float minX = -420f, maxX = 420f, minZ = 186f, maxZ = 440f;
            int placed = 0;
            for (int attempt = 0; attempt < 12000 && placed < 420; attempt++)
            {
                float x = Next(minX, maxX), z = Next(minZ, maxZ);
                // Noise breaks the forest into clumps with clearings between them.
                if (Noise(Mathf.InverseLerp(minX, maxX, x), Mathf.InverseLerp(minZ, maxZ, z), 7, 5, 21) < 0.45f)
                    continue;
                if (Mathf.Abs(x - RiverX(z)) < RiverWidth(z) * 0.5f + 7f)
                    continue;
                if (Mathf.Abs(x - HouseX) < 30f && Mathf.Abs(z - HouseZ) < 28f)
                    continue;

                float width = Next(5f, 9f), height = Next(7f, 12f);
                AddTree(forest.transform, new Vector3(x, ValleyHeight(z), z), width, height, foliage[random.Next(foliage.Length)]);
                placed++;
            }
        }

        static void AddBackdropSprite(Transform parent, string name, Sprite sprite, Vector3 centre, float scale, int sortingOrder)
        {
            SpriteRenderer renderer = AddSprite(parent, name, sprite);
            renderer.sortingOrder = sortingOrder;
            renderer.transform.localScale = Vector3.one * scale;
            // Sprites are pivoted at the bottom centre, so drop by half the height to centre them.
            renderer.transform.position = centre - Vector3.up * (sprite.bounds.size.y * scale * 0.5f);
        }

        static void BuildInteractables(Transform parent, float groundY)
        {
            var root = new GameObject("Interactables");
            root.transform.SetParent(parent, false);

            AddCompanion(root.transform, new Vector3(TreeX - 2.2f, groundY, 0.6f), "Ch1_Someone");

            // Props that are there to be looked at.
            GameObject bench = AddSpot(root.transform, "Bench", 8.6f, "Sit", "Ch1_Bench", 1f, 1.5f);
            AddBench(bench.transform);

            Material red = EnsureMaterial("MapleRed", new Color(0.80f, 0.27f, 0.14f));
            Material orange = EnsureMaterial("MapleOrange", new Color(0.91f, 0.50f, 0.15f));
            GameObject leaves = AddSpot(root.transform, "LeafPile", 0.8f, "Leaves", "Ch1_Leaves", 0.8f, 1.1f);
            AddPrimitive(leaves.transform, "Pile1", PrimitiveType.Sphere, new Vector3(0f, 0.08f, 1f), new Vector3(1.3f, 0.35f, 0.9f), orange);
            AddPrimitive(leaves.transform, "Pile2", PrimitiveType.Sphere, new Vector3(0.45f, 0.06f, 0.8f), new Vector3(0.8f, 0.25f, 0.7f), red);
            AddPrimitive(leaves.transform, "Pile3", PrimitiveType.Sphere, new Vector3(-0.4f, 0.05f, 1.25f), new Vector3(0.7f, 0.22f, 0.6f), red);

            AddSpot(root.transform, "Tree", TreeX, "Look", "Ch1_Tree", 0.9f, 2.4f);
            AddSpot(root.transform, "Stone", -1.5f, "Look", "Ch1_Stone", 1f, 1.2f);

            // Places to stop and take in the view. Nothing stands here; the prompt is the marker.
            AddSpot(root.transform, "RiverView", -9.5f, "Look at the river", "Ch1_River", 1.2f, 2.1f);
            AddSpot(root.transform, "HouseView", -5.5f, "Look at the house", "Ch1_House", 1.2f, 2.1f);
            AddSpot(root.transform, "SunsetView", 11.5f, "Watch the sunset", "Ch1_Sunset", 1.2f, 2.1f);
        }

        /// <summary>An interactable standing on the hill at the given X, on the walking plane.</summary>
        static GameObject AddSpot(Transform parent, string name, float x, string prompt, string node, float radius, float promptHeight)
        {
            var spot = new GameObject(name);
            spot.transform.SetParent(parent);
            spot.transform.position = new Vector3(x, HillHeight(x), 0f);
            AddInteractable(spot, prompt, node, radius, promptHeight);
            return spot;
        }

        // Valley floor seen from the hill: it drops away behind the hilltop, runs flat,
        // then rises gently towards the distant hills so the far side faces the camera.
        static float ValleyHeight(float z)
        {
            if (z < 60f)
                return Mathf.Lerp(-2f, -16f, Mathf.InverseLerp(HillFarZ, 60f, z));
            if (z < 110f)
                return -16f;
            return Mathf.Lerp(-16f, 0f, Mathf.InverseLerp(110f, 430f, z));
        }

        // The river winds from the distant hills on the right towards the near left, widening as it comes.
        static float RiverX(float z) =>
            Mathf.Lerp(-170f, 130f, Mathf.InverseLerp(170f, 430f, z)) + 34f * Mathf.Sin(z * 0.035f);

        static float RiverWidth(float z) => Mathf.Lerp(30f, 9f, Mathf.InverseLerp(170f, 430f, z));

        static Mesh EnsureValleyMesh()
        {
            string path = $"{Root}/Art/Environments/Valley_Greybox.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            float[] stations = { HillFarZ, 60f, 110f, 430f, 640f };
            const float halfWidth = 900f;
            var vertices = new Vector3[stations.Length * 2];
            var triangles = new int[(stations.Length - 1) * 6];
            for (int i = 0; i < stations.Length; i++)
            {
                float y = ValleyHeight(stations[i]);
                vertices[i * 2] = new Vector3(-halfWidth, y, stations[i]);
                vertices[i * 2 + 1] = new Vector3(halfWidth, y, stations[i]);
            }
            for (int i = 0; i < stations.Length - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, t = i * 6;
                triangles[t] = a; triangles[t + 1] = c; triangles[t + 2] = b;
                triangles[t + 3] = b; triangles[t + 4] = c; triangles[t + 5] = d;
            }

            mesh = new Mesh { name = "Valley_Greybox", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh EnsureRiverMesh()
        {
            string path = $"{Root}/Art/Environments/River_Greybox.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            const float startZ = 150f, endZ = 440f, step = 5f;
            int stations = Mathf.RoundToInt((endZ - startZ) / step) + 1;
            var vertices = new Vector3[stations * 2];
            var triangles = new int[(stations - 1) * 6];
            for (int i = 0; i < stations; i++)
            {
                float z = startZ + i * step;
                float y = ValleyHeight(z) + 0.5f;
                float half = RiverWidth(z) * 0.5f;
                vertices[i * 2] = new Vector3(RiverX(z) - half, y, z);
                vertices[i * 2 + 1] = new Vector3(RiverX(z) + half, y, z);
            }
            for (int i = 0; i < stations - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, t = i * 6;
                triangles[t] = a; triangles[t + 1] = c; triangles[t + 2] = b;
                triangles[t + 3] = b; triangles[t + 4] = c; triangles[t + 5] = d;
            }

            mesh = new Mesh { name = "River_Greybox", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        internal static float HillHeight(float x)
        {
            if (x < PlateauMinX)
                return PlateauY * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-18f, PlateauMinX, x));
            if (x > PlateauMaxX)
                return Mathf.Lerp(PlateauY, 1.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PlateauMaxX, 20f, x)));
            return PlateauY;
        }

        static Mesh EnsureHillMesh()
        {
            string path = $"{Root}/Art/Environments/Hill_Greybox.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            // Grass on top, plus an earth face along the near edge so the ground reads as a solid band.
            const float minX = -30f, maxX = 30f, step = 1f, nearZ = -1.5f, farZ = HillFarZ, bottomY = -14f;
            int columns = Mathf.RoundToInt((maxX - minX) / step) + 1;
            var vertices = new Vector3[columns * 4];
            var uvs = new Vector2[columns * 4];
            const float uvScale = 0.2f;
            var top = new int[(columns - 1) * 6];
            var face = new int[(columns - 1) * 6];
            for (int i = 0; i < columns; i++)
            {
                float x = minX + i * step;
                float y = HillHeight(x);
                vertices[i * 4] = new Vector3(x, y, nearZ);
                vertices[i * 4 + 1] = new Vector3(x, y, farZ);
                vertices[i * 4 + 2] = new Vector3(x, y, nearZ);
                vertices[i * 4 + 3] = new Vector3(x, bottomY, nearZ);
                uvs[i * 4] = new Vector2(x, nearZ) * uvScale;
                uvs[i * 4 + 1] = new Vector2(x, farZ) * uvScale;
                uvs[i * 4 + 2] = new Vector2(x, y) * uvScale;
                uvs[i * 4 + 3] = new Vector2(x, bottomY) * uvScale;
            }
            for (int i = 0; i < columns - 1; i++)
            {
                int a = i * 4, b = a + 1, c = a + 4, d = a + 5, t = i * 6;
                top[t] = a; top[t + 1] = b; top[t + 2] = c;
                top[t + 3] = c; top[t + 4] = b; top[t + 5] = d;

                int e = a + 2, f = a + 3, g = a + 6, h = a + 7;
                face[t] = f; face[t + 1] = e; face[t + 2] = g;
                face[t + 3] = f; face[t + 4] = g; face[t + 5] = h;
            }

            mesh = new Mesh { name = "Hill_Greybox", vertices = vertices, uv = uvs, subMeshCount = 2 };
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(face, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
