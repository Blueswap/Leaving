using System.Collections.Generic;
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

            EdgeKit.MarkEdges();
            MoodKit.Apply(MoodKit.Golden);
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
            LeafCatchingConfig chapter1 = EnsureLeafConfig("LeafCatching_Ch1", "Ch1_Leaves", c => { });
            EnsureChapter3LeafConfig();
            LeafCatchingConfig quick = EnsureLeafConfig("LeafCatching_TestQuick", null, c =>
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

            AddMesh(backdrop.transform, "Valley", EnsureValleyMesh(), Vector3.zero, Vector3.one, FieldKit.PatchworkMaterial());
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
            BuildDepth(backdrop.transform);
        }

        static readonly Color Haze = new Color(0.98f, 0.76f, 0.62f);

        /// <summary>
        /// What makes the view deep (after the guides on painting depth: several layers, each farther one paler,
        /// bluer and lower in contrast; detail only near): a slope of bushes and young trees just below the hilltop,
        /// hedgerows across the near fields, woods on the far ridges in haze, bands of haze between the layers,
        /// birds against the sky, long grass along the hilltop, and leaves falling from the maple.
        /// </summary>
        static void BuildDepth(Transform backdrop)
        {
            var depth = new GameObject("Depth").transform;
            depth.SetParent(backdrop, false);
            var random = new System.Random(19);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Color[] autumn = { new Color(0.93f, 0.70f, 0.22f), new Color(0.88f, 0.50f, 0.17f), new Color(0.80f, 0.60f, 0.22f),
                new Color(0.70f, 0.32f, 0.15f), new Color(0.32f, 0.38f, 0.22f) };
            Color bark = new Color(0.46f, 0.34f, 0.26f);

            // The slope below the hilltop: bushes and young trees with their trunks showing, sharp and warm.
            for (int i = 0; i < 34; i++)
            {
                float z = Next(9f, 46f), x = Next(-60f, 70f);
                float y = ValleyHeight(x, z);
                Color colour = autumn[random.Next(autumn.Length)];
                if (i % 3 == 0)
                {
                    float h = Next(4f, 7f);
                    PaintKit.AddTrunk(depth, "SlopeTrunk", new Vector3(x, y, z + 0.05f), h * 0.3f, h * 0.75f, bark);
                    PaintKit.AddCanopy(depth, "SlopeTree", new Vector3(x, y + h * 0.75f, z), h * 0.8f, h * 0.65f, colour, i);
                }
                else
                    PaintKit.AddBush(depth, "SlopeBush", new Vector3(x, y, z), Next(2.5f, 4.5f), Next(1.6f, 2.6f), colour * 0.95f, i);
            }

            // Hedgerows across the near fields, broken by gates and gaps.
            foreach (float z in new[] { 78f, 118f, 158f })
            {
                float t = Mathf.InverseLerp(60f, 450f, z) * 0.5f;
                // Neighbouring hedges overlap; at one depth their draw order would be arbitrary and flicker.
                int hedge = 0;
                for (float x = -320f; x < 320f; x += Next(3.5f, 6f))
                {
                    if (Noise(Mathf.InverseLerp(-320f, 320f, x), z / 450f, 9, 3, 650) < 0.35f)
                        continue;
                    if (Mathf.Abs(x - RiverX(z)) < RiverWidth(z) * 0.5f + 2f)
                        continue;
                    Color colour = Color.Lerp(autumn[random.Next(autumn.Length)] * 0.85f, Haze, t);
                    PaintKit.AddBush(depth, "Hedge", new Vector3(x, ValleyHeight(x, z), z + hedge++ % 5 * 0.08f), Next(4f, 6.5f), Next(2.5f, 4.5f), colour, (int)x);
                }
            }

            ScatterFieldProps(backdrop, depth);

            // Woods along the crests of the far hills, pale with distance.
            Color hillWoods = Color.Lerp(new Color(0.46f, 0.33f, 0.32f), Haze, 0.45f);
            foreach (Vector4 hill in new[]
            {
                new Vector4(-420f, 30f, 520f, 520f), new Vector4(-120f, 45f, 560f, 460f), new Vector4(260f, 35f, 540f, 520f),
                new Vector4(560f, 25f, 500f, 420f), new Vector4(-600f, 28f, 480f, 420f)
            })
            {
                SpriteRenderer woods = AddSprite(depth, "RidgeWoods", PaintKit.Treeline());
                woods.transform.localPosition = new Vector3(hill.x, hill.y - 7f, hill.z);
                woods.transform.localScale = new Vector3(hill.w * 0.7f / 8f, 14f, 1f);
                woods.color = hillWoods * PaintKit.SceneLight;
            }

            // Haze between the layers: thin over the near valley, thicker in front of the far hills.
            foreach (Vector4 band in new[] { new Vector4(0f, 6f, 300f, 0.22f), new Vector4(0f, 12f, 455f, 0.45f) })
            {
                SpriteRenderer haze = AddSprite(depth, "Haze", PaintKit.HazeBand());
                haze.transform.localPosition = new Vector3(band.x, band.y - 20f, band.z);
                haze.transform.localScale = new Vector3(2400f, 5f, 1f);
                haze.color = new Color(Haze.r, Haze.g, Haze.b, band.w);
            }

            // Birds going home.
            for (int i = 0; i < 6; i++)
            {
                SpriteRenderer bird = AddSprite(depth, "Bird", PaintKit.Bird());
                bird.transform.localPosition = new Vector3(70f + i * 9f + Next(-4f, 4f), 52f + Next(-5f, 6f) - i * 1.5f, 320f);
                bird.transform.localScale = Vector3.one * Next(4f, 6f);
                bird.color = new Color(0.32f, 0.22f, 0.26f);
            }

            // Long grass along the back of the hilltop, and a little along its front edge, kept low.
            Color grass = new Color(0.62f, 0.62f, 0.32f);
            for (int i = 0; i < 40; i++)
            {
                float x = Next(-20f, 22f);
                PaintKit.AddGrassTuft(depth, new Vector3(x, HillHeight(x) - 0.05f, Next(2.8f, 4.4f)), Next(0.7f, 1.2f), grass * Next(0.8f, 1.05f), i % 2 == 0);
            }
            for (int i = 0; i < 16; i++)
            {
                float x = Next(-20f, 22f);
                PaintKit.AddGrassTuft(depth, new Vector3(x, HillHeight(x) - 0.03f, Next(-1.4f, -1.1f)), Next(0.35f, 0.5f), grass * 0.85f, i % 2 == 0);
            }

            AddFallingLeaves(depth);
        }

        /// <summary>
        /// Wheat, sheaves, bales, haystacks and fences over the fields from z 70 to 330. Kept off the river and its
        /// banks, out of the clearing round the house, clear of the hedgerows (a prop half inside a hedge reads as a
        /// mistake) and of the forest's trunks, and out of the parts of the valley the hill cameras never see.
        /// </summary>
        static void ScatterFieldProps(Transform backdrop, Transform depth)
        {
            var trunks = new List<Vector2>();
            Transform forest = backdrop.Find("Forest");
            if (forest != null)
                foreach (Transform child in forest)
                    if (child.name == "TreeTrunk")
                        trunks.Add(new Vector2(child.localPosition.x, child.localPosition.z));

            bool Blocked(float x, float z)
            {
                if (Mathf.Abs(x - RiverX(z)) < RiverWidth(z) * 0.5f + 8f)
                    return true;
                if (Mathf.Abs(x - HouseX) < 30f && Mathf.Abs(z - HouseZ) < 28f)
                    return true;
                // The hedgerows stand at these depths, spread over a third of a metre.
                foreach (float hedge in new[] { 78f, 118f, 158f })
                    if (Mathf.Abs(z - hedge - 0.16f) < 1.6f)
                        return true;
                // Outside the widest view from the hill (the cameras range over x -14 to 14, looking along z).
                if (Mathf.Abs(x) > 50f + 0.8f * z)
                    return true;
                foreach (Vector2 trunk in trunks)
                    if (Mathf.Abs(x - trunk.x) < 3f && Mathf.Abs(z - trunk.y) < 3f)
                        return true;
                return false;
            }

            FieldKit.Scatter(depth, 23, Rect.MinMaxRect(-320f, 70f, 320f, 330f), ValleyHeight, Blocked, Haze);
        }

        /// <summary>Maple leaves coming loose from the tree and drifting down past it, a few at a time.</summary>
        static void AddFallingLeaves(Transform parent)
        {
            var leavesObject = new GameObject("FallingLeaves");
            leavesObject.transform.SetParent(parent, false);
            leavesObject.transform.localPosition = new Vector3(TreeX, PlateauY + 6.2f, 1.2f);
            var system = leavesObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 9f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.015f;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.30f, 0.14f), new Color(0.95f, 0.62f, 0.18f));
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 1.4f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6f, 1.5f, 0.5f);
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.25f, -0.4f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.4f;
            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            Material material = EnsureTransparentMaterial("FallingLeaf", Color.white);
            Texture leaf = MenuArt.MenuLeaf().texture;
            if (material.GetTexture("_BaseMap") != leaf)
            {
                material.SetTexture("_BaseMap", leaf);
                EditorUtility.SetDirty(material);
            }
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        static void BuildHouse(Transform backdrop)
        {
            var house = new GameObject("House");
            house.transform.SetParent(backdrop);
            house.transform.SetPositionAndRotation(new Vector3(HouseX, ValleyHeight(HouseX, HouseZ), HouseZ), Quaternion.Euler(0f, -18f, 0f));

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
            for (int attempt = 0; attempt < 20000 && placed < 560; attempt++)
            {
                float x = Next(minX, maxX), z = Next(minZ, maxZ);
                // Noise breaks the forest into woods with fields between them, so the trees crowd into masses
                // instead of scattering evenly.
                if (Noise(Mathf.InverseLerp(minX, maxX, x), Mathf.InverseLerp(minZ, maxZ, z), 7, 5, 21) < 0.55f)
                    continue;
                if (Mathf.Abs(x - RiverX(z)) < RiverWidth(z) * 0.5f + 7f)
                    continue;
                if (Mathf.Abs(x - HouseX) < 30f && Mathf.Abs(z - HouseZ) < 28f)
                    continue;

                float width = Next(6f, 11f), height = Next(7f, 12f);
                // Farther woods are paler and closer to the colour of the haze.
                float distance = Mathf.InverseLerp(186f, 440f, z) * 0.45f;
                Color colour = Color.Lerp(PaintKit.BaseColour(foliage[random.Next(foliage.Length)]), Haze, distance);
                AddTree(forest.transform, "Tree", new Vector3(x, ValleyHeight(x, z), z), width, height, colour, Color.Lerp(TreeBark, Haze, distance));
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

            GameObject leaves = AddSpot(root.transform, "LeafPile", 0.8f, "Leaves", "Ch1_Leaves", 0.8f, 1.1f);
            PaintKit.AddLeafPile(leaves.transform, "Pile1", new Vector3(-0.1f, 0f, 1.1f), 2.2f, 2, Color.white);
            PaintKit.AddLeafPile(leaves.transform, "Pile2", new Vector3(0.6f, 0f, 0.8f), 1.3f, 0, Color.white);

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

        /// <summary>
        /// The valley floor seen from the hill: it drops away behind the hilltop, runs flat, then rises gently towards
        /// the distant hills so the far side faces the camera. Beyond the near fields it also rolls, so the patchwork
        /// of fields lies over swells instead of a billiard table.
        /// </summary>
        internal static float ValleyHeight(float x, float z) => ValleyBase(z) + ValleyRoll(x, z);

        static float ValleyBase(float z)
        {
            if (z < 60f)
                return Mathf.Lerp(-2f, -16f, Mathf.InverseLerp(HillFarZ, 60f, z));
            if (z < 110f)
                return -16f;
            return Mathf.Lerp(-16f, 0f, Mathf.InverseLerp(110f, 430f, z));
        }

        /// <summary>
        /// The swells: two octaves of noise at fixed seeds. None on the near slope (the hilltop silhouette and the
        /// walkable view stay as they were), growing to four metres by z = 140. Faded to nothing beside the river
        /// (its banks must be level with the water) and across the clearing round the house (the house is flat-footed).
        /// </summary>
        static float ValleyRoll(float x, float z)
        {
            float amplitude = 4f * Ramp(70f, 140f, z);
            if (amplitude <= 0f)
                return 0f;

            float bank = Mathf.Abs(x - RiverX(z)) - (RiverWidth(z) * 0.5f + 12f);
            float clearing = Mathf.Max(Mathf.Abs(x - HouseX) - 30f, Mathf.Abs(z - HouseZ) - 28f);
            float fade = Ramp(0f, 20f, bank) * Ramp(0f, 20f, clearing);
            if (fade <= 0f)
                return 0f;

            float u = (x + ValleyHalfWidth) / (2f * ValleyHalfWidth), v = z / ValleyEndZ;
            float broad = Noise(u, v, 26, 11, 31) - 0.5f;
            float fine = Noise(u, v, 45, 20, 83) - 0.5f;
            return amplitude * fade * (broad * 1.5f + fine * 0.5f);
        }

        const float ValleyHalfWidth = 900f, ValleyEndZ = 640f;

        // The river winds from the distant hills on the right towards the near left, widening as it comes.
        static float RiverX(float z) =>
            Mathf.Lerp(-170f, 130f, Mathf.InverseLerp(170f, 430f, z)) + 34f * Mathf.Sin(z * 0.035f);

        static float RiverWidth(float z) => Mathf.Lerp(30f, 9f, Mathf.InverseLerp(170f, 430f, z));

        /// <summary>
        /// The valley as a grid, 8 m across and 4 m deep, with the heights from <see cref="ValleyHeight"/>. The near
        /// slope is two rows (its profile is a straight line from the hill's far edge to z = 60); the rolling part
        /// starts at 60 so its rows land on whole steps.
        /// </summary>
        static Mesh EnsureValleyMesh()
        {
            string path = $"{Root}/Art/Environments/Valley_Rolling.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            const float stepX = 8f, stepZ = 4f, startRollZ = 60f;
            int columns = Mathf.RoundToInt(2f * ValleyHalfWidth / stepX) + 1;
            int rows = 1 + Mathf.RoundToInt((ValleyEndZ - startRollZ) / stepZ) + 1;
            var vertices = new Vector3[columns * rows];
            for (int row = 0; row < rows; row++)
            {
                float z = row == 0 ? HillFarZ : startRollZ + (row - 1) * stepZ;
                for (int column = 0; column < columns; column++)
                {
                    float x = -ValleyHalfWidth + column * stepX;
                    vertices[row * columns + column] = new Vector3(x, ValleyHeight(x, z), z);
                }
            }
            var triangles = new int[(rows - 1) * (columns - 1) * 6];
            int t = 0;
            for (int row = 0; row < rows - 1; row++)
                for (int column = 0; column < columns - 1; column++)
                {
                    int a = row * columns + column, b = a + 1, c = a + columns, d = c + 1;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }

            mesh = new Mesh { name = "Valley_Rolling", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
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
                float y = ValleyHeight(RiverX(z), z) + 0.5f;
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
