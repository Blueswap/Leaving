using System;
using System.IO;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.LeafCatching;
using Leaving.Player;
using Leaving.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Yarn.Unity;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Builds the greybox Chapter 1 scene and the leaf-catching test scene from code,
    /// along with the placeholder assets they need. Existing assets are kept, so
    /// placeholder art can be replaced without the builder overwriting it.
    /// Rebuilding a scene replaces the scene file.
    /// </summary>
    public static class Chapter1SceneBuilder
    {
        const string Root = "Assets/_Game";
        const string InputPath = Root + "/Input/LeavingInput.inputactions";
        const string YarnProjectPath = Root + "/Dialogue/Leaving.yarnproject";
        const string DialoguePrefabPath = "Packages/dev.yarnspinner.unity/Prefabs/Dialogue System.prefab";
        const string Chapter1ScenePath = Root + "/Scenes/Chapter1.unity";
        const string TestScenePath = Root + "/Scenes/Tests/LeafCatching_Test.unity";

        // Hill profile: a flat hilltop around the tree with slopes on both sides.
        const float PlateauY = 3f;
        const float PlateauMinX = -4f;
        const float PlateauMaxX = 10f;
        const float TreeX = 5.5f;

        // Depth of the hilltop behind the walking plane. Past it the ground drops away to the valley.
        const float HillFarZ = 4.5f;
        const float HouseX = -45f, HouseZ = 200f;

        // Sky colour at the horizon.
        static readonly Color Sky = new Color(1f, 0.76f, 0.44f);
        static readonly Color PanelColor = new Color(0.10f, 0.08f, 0.07f, 0.86f);
        static readonly Color Cream = new Color(0.97f, 0.93f, 0.86f);
        static readonly Color Ink = new Color(0.16f, 0.12f, 0.10f);

        [MenuItem("Leaving/Build/Chapter 1 Scene")]
        public static void BuildChapter1() => Build(Chapter1ScenePath, false);

        [MenuItem("Leaving/Build/Leaf Catching Test Scene")]
        public static void BuildLeafCatchingTest() => Build(TestScenePath, true);

        static void Build(string scenePath, bool testScene)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            foreach (string folder in new[] { "Input", "Art/Materials", "Art/Sprites/Characters", "Art/Textures", "Art/Sprites/Background", "Art/Sprites/UI", "Art/Animations/Player", "Art/Animations/Companion", "Art/Environments",
                         "Prefabs/Minigames", "Data/Minigames", "Scenes/Tests" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();

            // Assets are loaded after the new scene opens: opening a scene unloads unreferenced assets.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            InputActionAsset input = EnsureInputAsset();

            BuildLighting();
            float groundY = BuildEnvironment();

            // Player
            var player = new GameObject("Player");
            player.transform.position = new Vector3(testScene ? 2f : -8f, HillHeight(testScene ? 2f : -8f), 0f);
            SpriteRenderer playerSprite = AddSprite(player.transform, "Sprite",
                EnsureSprite("Characters/Player", 128, 256, 146f, (u, v) => PaintCharacter(u, v, PlayerPalette)));
            var catchZoneObject = new GameObject("CatchZone");
            catchZoneObject.transform.SetParent(player.transform, false);
            catchZoneObject.transform.localPosition = new Vector3(0.35f, 0f, 0f);
            var catchZone = catchZoneObject.AddComponent<BoxCollider>();
            catchZone.isTrigger = true;
            catchZone.center = new Vector3(0f, 1.3f, 0f);
            catchZone.size = new Vector3(1.5f, 2.6f, 2f);
            var cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(player.transform, false);
            cameraTarget.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            var movement = player.AddComponent<PlayerMovement>();
            Set(movement, "actions", input);
            Set(movement, "sprite", playerSprite);
            Set(movement, "forwardAnchor", catchZoneObject.transform);

            var animator = playerSprite.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = EnsurePlayerAnimator();
            var animation = player.AddComponent<PlayerAnimation>();
            Set(animation, "movement", movement);
            Set(animation, "animator", animator);

            BuildCamera(cameraTarget.transform);

            // Chapter systems
            var systems = new GameObject("Chapter");
            var chapter = systems.AddComponent<ChapterState>();
            var controller = systems.AddComponent<MinigameController>();

            // Leaf-catching
            var leafRoot = new GameObject("LeafCatching");
            var canopy = new GameObject("CanopyCenter");
            canopy.transform.SetParent(leafRoot.transform, false);
            canopy.transform.position = new Vector3(TreeX - 2f, groundY + 6f, 0f);
            var groundLine = new GameObject("GroundLine");
            groundLine.transform.SetParent(leafRoot.transform, false);
            groundLine.transform.position = new Vector3(TreeX - 2f, groundY + 0.15f, 0f);

            var spawner = leafRoot.AddComponent<LeafSpawner>();
            Set(spawner, "leafPrefab", EnsureLeafPrefab());
            Set(spawner, "canopyCenter", canopy.transform);
            Set(spawner, "groundLine", groundLine.transform);

            var minigame = leafRoot.AddComponent<LeafCatchingMinigame>();
            Set(minigame, "spawner", spawner);
            Set(minigame, "catchZone", catchZone);
            Set(minigame, "actions", input);

            LeafCatchingConfig chapter1Config = EnsureLeafConfig("LeafCatching_Ch1", c => { });
            EnsureLeafConfig("LeafCatching_Ch3", c =>
            {
                c.spawnInterval = 1.6f;
                c.fallSpeed = 1.8f;
                c.windStrength = 0.9f;
                c.targetCount = 6;
                c.timeLimit = 40f;
                c.companionCalloutsEnabled = false;
            });
            LeafCatchingConfig quickConfig = EnsureLeafConfig("LeafCatching_TestQuick", c =>
            {
                c.targetCount = 3;
                c.timeLimit = 12f;
            });

            Set(controller, "minigame", minigame);
            Set(controller, "config", testScene ? quickConfig : chapter1Config);
            Set(controller, "chapter", chapter);

            // UI
            Canvas canvas = BuildCanvas();
            BuildLeafHud(canvas.transform, minigame);

            if (testScene)
            {
                // The chapter scene gets its event system from the Yarn dialogue prefab.
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var runner = systems.AddComponent<MinigameTestRunner>();
                Set(runner, "controller", controller);
            }
            else
            {
                InteractPrompt prompt = BuildPrompt(canvas.transform);
                DialogueBridge bridge = BuildDialogue(movement, controller, chapter);

                var interactor = player.AddComponent<Interactor>();
                Set(interactor, "actions", input);
                Set(interactor, "dialogue", bridge);
                Set(interactor, "prompt", prompt);

                BuildInteractables(groundY);
            }

            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath, !testScene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {scenePath}");
        }

        // ---------------------------------------------------------------- scene pieces

        static void BuildLighting()
        {
            RenderSettings.skybox = EnsureSkyMaterial();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.78f, 0.66f, 0.58f);
            // No fog: the backdrop is hundreds of units away and would wash out.
            RenderSettings.fog = false;

            // Low sunset light coming from the sun in the backdrop, towards the camera.
            var lightObject = new GameObject("Sun Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.74f, 0.48f);
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(16f, 188f, 0f);
        }

        static void BuildCamera(Transform target)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = Sky;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CinemachineBrain>();

            var followObject = new GameObject("CM Follow");
            // Low, level and close: the ground fills the lower third and only the underside
            // of the canopy shows at the top of the frame.
            var follow = followObject.AddComponent<CinemachineCamera>();
            follow.Follow = target;
            LensSettings lens = follow.Lens;
            lens.FieldOfView = 40f;
            lens.FarClipPlane = 2000f;
            follow.Lens = lens;

            var body = followObject.AddComponent<CinemachineFollow>();
            body.FollowOffset = new Vector3(0f, 0.05f, -8.5f);
            // Slow vertical damping keeps the camera from bouncing with every jump.
            body.TrackerSettings.PositionDamping = new Vector3(0.8f, 1.2f, 0f);

            followObject.transform.position = target.position + body.FollowOffset;
            cameraObject.transform.SetPositionAndRotation(followObject.transform.position, followObject.transform.rotation);
        }

        /// <returns>Height of the flat hilltop.</returns>
        static float BuildEnvironment()
        {
            var environment = new GameObject("Environment");

            var hill = new GameObject("Hill");
            hill.transform.SetParent(environment.transform);
            Mesh hillMesh = EnsureHillMesh();
            hill.AddComponent<MeshFilter>().sharedMesh = hillMesh;
            hill.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass)),
                EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth))
            };
            hill.AddComponent<MeshCollider>().sharedMesh = hillMesh;
            hill.isStatic = true;

            // Maple tree, set back from the walking plane.
            var tree = new GameObject("MapleTree");
            tree.transform.SetParent(environment.transform);
            tree.transform.position = new Vector3(TreeX, PlateauY, 2.2f);
            Material bark = EnsureMaterial("Bark", new Color(0.33f, 0.22f, 0.16f), EnsureTexture("Bark", 256, 256, PaintBark), 2f);
            Material leavesA = EnsureMaterial("MapleRed", new Color(0.80f, 0.27f, 0.14f));
            Material leavesB = EnsureMaterial("MapleOrange", new Color(0.91f, 0.50f, 0.15f));
            AddPrimitive(tree.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 2.2f, 0f), new Vector3(0.7f, 2.2f, 0.7f), bark);
            AddPrimitive(tree.transform, "Canopy1", PrimitiveType.Sphere, new Vector3(0f, 6f, 0f), new Vector3(6f, 4f, 5f), leavesA);
            AddPrimitive(tree.transform, "Canopy2", PrimitiveType.Sphere, new Vector3(-2.6f, 5.2f, -0.4f), new Vector3(4.2f, 3f, 4f), leavesB);
            AddPrimitive(tree.transform, "Canopy3", PrimitiveType.Sphere, new Vector3(2.4f, 5.4f, 0.3f), new Vector3(4f, 3.2f, 4f), leavesB);
            AddPrimitive(tree.transform, "Canopy4", PrimitiveType.Sphere, new Vector3(-0.6f, 7.2f, 0.4f), new Vector3(3.6f, 2.6f, 3.4f), leavesA);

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
                EnsureUnlitMaterial("River", new Color(1f, 0.82f, 0.58f)));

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
                AddPrimitive(forest.transform, "Tree", PrimitiveType.Sphere,
                    new Vector3(x, ValleyHeight(z) + height * 0.42f, z), new Vector3(width, height, width),
                    foliage[random.Next(foliage.Length)]);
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

        static void BuildInteractables(float groundY)
        {
            var root = new GameObject("Interactables");

            var companion = new GameObject("Companion");
            companion.transform.SetParent(root.transform);
            companion.transform.position = new Vector3(TreeX - 2.2f, groundY, 0.6f);
            SpriteRenderer companionSprite = AddSprite(companion.transform, "Sprite",
                EnsureSprite("Characters/Companion", 128, 256, 146f, (u, v) => PaintCharacter(u, v, CompanionPalette)));
            companionSprite.flipX = true;
            companionSprite.gameObject.AddComponent<Animator>().runtimeAnimatorController = EnsureCompanionAnimator();
            AddInteractable(companion, "Talk", "Ch1_Someone", 1f, 2f);

            // Props that are there to be looked at.
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            GameObject bench = AddSpot(root.transform, "Bench", 8.6f, "Sit", "Ch1_Bench", 1f, 1.5f);
            AddPrimitive(bench.transform, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.55f, 1.2f), new Vector3(2.2f, 0.12f, 0.6f), wood);
            AddPrimitive(bench.transform, "Back", PrimitiveType.Cube, new Vector3(0f, 0.95f, 1.46f), new Vector3(2.2f, 0.5f, 0.08f), wood);
            AddPrimitive(bench.transform, "LegLeft", PrimitiveType.Cube, new Vector3(-0.9f, 0.27f, 1.2f), new Vector3(0.12f, 0.55f, 0.5f), wood);
            AddPrimitive(bench.transform, "LegRight", PrimitiveType.Cube, new Vector3(0.9f, 0.27f, 1.2f), new Vector3(0.12f, 0.55f, 0.5f), wood);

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

        static void AddInteractable(GameObject target, string prompt, string node, float radius, float promptHeight)
        {
            var interactable = target.AddComponent<Interactable>();
            Set(interactable, "prompt", prompt);
            Set(interactable, "yarnNode", node);
            Set(interactable, "radius", radius);
            Set(interactable, "promptOffset", new Vector3(0f, promptHeight, 0f));
        }

        static DialogueBridge BuildDialogue(PlayerMovement player, MinigameController controller, ChapterState chapter)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialoguePrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var runner = instance.GetComponentInChildren<DialogueRunner>(true);
            var advancer = instance.GetComponentInChildren<LineAdvancer>(true);

            Set(runner, "yarnProject", AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath));
            // Advance lines with the same Interact action the player uses.
            SetEnum(advancer, "inputMode", 0);
            Set(advancer, "hasTransferredLegacyMapping", true);
            foreach (MonoBehaviour component in advancer.GetComponents<MonoBehaviour>())
                if (component is ILineAdvancerInput)
                    UnityEngine.Object.DestroyImmediate(component);
            var advancerInput = advancer.gameObject.AddComponent<Yarn.Unity.LineAdvancerInput.InputActions>();
            Set(advancerInput, "lineAdvancer", advancer);
            Set(advancerInput, "hurryUpLineAction", FindActionReference("Interact"));
            // Player scripts own the action's enabled state; Yarn must not disable it after a conversation.
            Set(advancerInput, "enableActions", false);

            var bridge = instance.AddComponent<DialogueBridge>();
            Set(bridge, "runner", runner);
            Set(bridge, "player", player);
            Set(bridge, "minigames", controller);
            Set(bridge, "chapter", chapter);
            return bridge;
        }

        // ---------------------------------------------------------------- UI

        static Canvas BuildCanvas()
        {
            var canvasObject = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>A dark box holding a key cap and the action, sized to its contents.</summary>
        static InteractPrompt BuildPrompt(Transform canvas)
        {
            RectTransform box = AddPanel(canvas, "InteractPrompt", Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(200f, 64f), PanelColor);
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 22, 10, 10);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform keyCap = AddPanel(box, "KeyCap", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f), Cream);
            var keySize = keyCap.gameObject.AddComponent<LayoutElement>();
            keySize.minWidth = keySize.minHeight = keySize.preferredWidth = keySize.preferredHeight = 44f;

            // The letter fills the key cap and centres itself, so it stays centred whatever the glyph's width.
            TMP_Text keyText = AddText(keyCap, "Key", 28f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Ink);
            keyText.rectTransform.anchorMin = Vector2.zero;
            keyText.rectTransform.anchorMax = Vector2.one;
            keyText.rectTransform.offsetMin = keyText.rectTransform.offsetMax = Vector2.zero;
            keyText.textWrappingMode = TextWrappingModes.NoWrap;
            keyText.fontStyle = FontStyles.Bold;
            keyText.text = "E";
            TMP_Text text = AddText(box, "Action", 32f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 44f), Cream);

            var prompt = canvas.gameObject.AddComponent<InteractPrompt>();
            Set(prompt, "label", box);
            Set(prompt, "text", text);
            Set(prompt, "keyText", keyText);
            return prompt;
        }

        static void BuildLeafHud(Transform canvas, LeafCatchingMinigame minigame)
        {
            var root = new GameObject("LeafCatchingHud", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            Vector2 centre = new Vector2(0.5f, 0.5f);
            RectTransform counterBox = AddPanel(root.transform, "CounterBox", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -36f), new Vector2(360f, 76f), PanelColor);
            TMP_Text counter = AddText(counterBox, "Counter", 40f, TextAlignmentOptions.Center,
                centre, centre, Vector2.zero, new Vector2(340f, 60f), Cream);
            RectTransform timerBox = AddPanel(root.transform, "TimerBox", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -36f), new Vector2(140f, 76f), PanelColor);
            TMP_Text timer = AddText(timerBox, "Timer", 48f, TextAlignmentOptions.Center,
                centre, centre, Vector2.zero, new Vector2(120f, 60f), Cream);
            TMP_Text callout = AddText(root.transform, "Callout", 40f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(700f, 70f), Cream);
            TMP_Text result = AddText(root.transform, "Result", 72f, TextAlignmentOptions.Center,
                centre, centre, new Vector2(0f, 120f), new Vector2(1000f, 120f), Cream);

            // The HUD script lives on the canvas so it stays enabled while its root is hidden.
            var hud = canvas.gameObject.AddComponent<LeafCatchingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            Set(hud, "counter", counter);
            Set(hud, "timer", timer);
            Set(hud, "callout", callout);
            Set(hud, "result", result);
        }

        /// <summary>A rounded box, used to lift UI text off the scenery behind it.</summary>
        static RectTransform AddPanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 dimensions, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;

            var image = panel.AddComponent<Image>();
            image.sprite = EnsurePanelSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        static TMP_Text AddText(Transform parent, string name, float size, TextAlignmentOptions alignment,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 dimensions, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var rect = (RectTransform)textObject.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        // ---------------------------------------------------------------- assets

        static InputActionAsset EnsureInputAsset()
        {
            if (!File.Exists(InputPath))
            {
                var asset = ScriptableObject.CreateInstance<InputActionAsset>();
                asset.name = "LeavingInput";
                InputActionMap map = asset.AddActionMap("Player");

                InputAction move = map.AddAction("Move", InputActionType.Value);
                move.expectedControlType = "Vector2";
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                    .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
                move.AddBinding("<Gamepad>/leftStick");
                move.AddBinding("<Gamepad>/dpad");

                InputAction jump = map.AddAction("Jump", InputActionType.Button);
                jump.AddBinding("<Keyboard>/space");
                jump.AddBinding("<Gamepad>/buttonSouth");

                InputAction interact = map.AddAction("Interact", InputActionType.Button);
                interact.AddBinding("<Keyboard>/e");
                interact.AddBinding("<Gamepad>/buttonWest");

                File.WriteAllText(InputPath, asset.ToJson());
                UnityEngine.Object.DestroyImmediate(asset);
                AssetDatabase.ImportAsset(InputPath);
            }
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        static InputActionReference FindActionReference(string actionName)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(InputPath))
                if (asset is InputActionReference reference && reference.action.name == actionName)
                    return reference;
            throw new ArgumentException($"No action '{actionName}' in {InputPath}.");
        }

        static Material EnsureMaterial(string name, Color color, Texture2D texture = null, float tilingX = 1f)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0f);
                AssetDatabase.CreateAsset(material, path);
            }

            // Only fill an empty texture slot, so a texture assigned by hand is kept.
            if (texture != null && material.GetTexture("_BaseMap") == null)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", new Vector2(tilingX, 1f));
                material.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        static Material EnsureSkyMaterial()
        {
            // The texture is ensured first so a deleted Sky.png is repainted even when the material exists.
            Texture2D texture = EnsureTexture("Sky", 1024, 512, PaintSky);

            string path = $"{Root}/Art/Materials/Sky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            // Latitude-longitude panorama: the texture's vertical middle is the horizon.
            material = new Material(Shader.Find("Skybox/Panoramic"));
            material.SetTexture("_MainTex", texture);
            material.SetFloat("_Mapping", 1f);
            material.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material EnsureUnlitMaterial(string name, Color color)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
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

        // A pitched roof one unit wide, deep and tall, with its ridge along X.
        static Mesh EnsureRoofMesh()
        {
            string path = $"{Root}/Art/Environments/Roof_Prism.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            Vector3 frontLeft = new Vector3(-0.5f, 0f, -0.5f), frontRight = new Vector3(0.5f, 0f, -0.5f);
            Vector3 backLeft = new Vector3(-0.5f, 0f, 0.5f), backRight = new Vector3(0.5f, 0f, 0.5f);
            Vector3 ridgeLeft = new Vector3(-0.5f, 1f, 0f), ridgeRight = new Vector3(0.5f, 1f, 0f);
            // Each face has its own vertices so the edges stay sharp.
            var vertices = new[]
            {
                frontLeft, ridgeLeft, ridgeRight, frontRight,
                backRight, ridgeRight, ridgeLeft, backLeft,
                backLeft, ridgeLeft, frontLeft,
                frontRight, ridgeRight, backRight
            };
            var triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 11, 12, 13 };

            mesh = new Mesh { name = "Roof_Prism", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static float HillHeight(float x)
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

        /// <summary>
        /// Animator controller with Idle, Walk, Jump and Fall states, each playing a placeholder clip.
        /// PlayerAnimation chooses the state, so the controller has no transitions.
        /// </summary>
        static RuntimeAnimatorController EnsurePlayerAnimator()
        {
            Sprite idle = EnsureSprite("Characters/Player", 128, 256, 146f, (u, v) => PaintCharacter(u, v, PlayerPalette));
            var walk = new Sprite[WalkPoses.Length];
            for (int i = 0; i < walk.Length; i++)
            {
                CharacterPose pose = WalkPoses[i];
                walk[i] = EnsureSprite($"Characters/Player_Walk{i + 1}", 128, 256, 146f,
                    (u, v) => PaintCharacter(u, v, PlayerPalette, pose));
            }
            Sprite jump = EnsureSprite("Characters/Player_Jump", 128, 256, 146f,
                (u, v) => PaintCharacter(u, v, PlayerPalette, JumpPose));
            Sprite fall = EnsureSprite("Characters/Player_Fall", 128, 256, 146f,
                (u, v) => PaintCharacter(u, v, PlayerPalette, FallPose));

            AnimationClip idleClip = EnsureClip("Player", "Player_Idle", 8f, idle);
            AnimationClip walkClip = EnsureClip("Player", "Player_Walk", 8f, walk);
            AnimationClip jumpClip = EnsureClip("Player", "Player_Jump", 8f, jump);
            AnimationClip fallClip = EnsureClip("Player", "Player_Fall", 8f, fall);

            string path = $"{Root}/Art/Animations/Player/Player.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
                return existing;

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            states.defaultState = AddState(states, "Idle", idleClip);
            AddState(states, "Walk", walkClip);
            AddState(states, "Jump", jumpClip);
            AddState(states, "Fall", fallClip);
            return controller;
        }

        /// <summary>Companion controller with one Idle state: a slow breath and an occasional blink.</summary>
        static RuntimeAnimatorController EnsureCompanionAnimator()
        {
            Sprite rest = EnsureSprite("Characters/Companion", 128, 256, 146f, (u, v) => PaintCharacter(u, v, CompanionPalette));
            Sprite breathe = EnsureSprite("Characters/Companion_Idle2", 128, 256, 146f,
                (u, v) => PaintCharacter(u, v, CompanionPalette, new CharacterPose { Bob = 2f }));
            Sprite blink = EnsureSprite("Characters/Companion_Blink", 128, 256, 146f,
                (u, v) => PaintCharacter(u, v, CompanionPalette, new CharacterPose { EyesClosed = true }));

            // Two seconds at 4 frames per second: breathe in and out twice, blink once.
            AnimationClip idleClip = EnsureClip("Companion", "Companion_Idle", 4f,
                rest, rest, breathe, breathe, rest, blink, breathe, breathe);

            string path = $"{Root}/Art/Animations/Companion/Companion.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
                return existing;

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            states.defaultState = AddState(states, "Idle", idleClip);
            return controller;
        }

        static AnimatorState AddState(AnimatorStateMachine states, string name, AnimationClip clip)
        {
            AnimatorState state = states.AddState(name);
            state.motion = clip;
            return state;
        }

        /// <summary>
        /// Creates a looping sprite-swap clip if none exists yet.
        /// An existing clip is kept, unless one of its frames points at a sprite that no longer exists.
        /// </summary>
        static AnimationClip EnsureClip(string character, string name, float frameRate, params Sprite[] frames)
        {
            string path = $"{Root}/Art/Animations/{character}/{name}.anim";
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null)
            {
                ObjectReferenceKeyframe[] existing = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                if (existing != null && existing.Length > 0 && Array.TrueForAll(existing, key => key.value != null))
                    return clip;
            }

            // A multi-frame clip ends on a repeat of its first frame so the last frame gets its full duration.
            int keyCount = frames.Length > 1 ? frames.Length + 1 : 1;
            var keys = new ObjectReferenceKeyframe[keyCount];
            for (int i = 0; i < keyCount; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / frameRate, value = frames[i % frames.Length] };

            bool isNew = clip == null;
            if (isNew)
                clip = new AnimationClip { frameRate = frameRate };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew)
                AssetDatabase.CreateAsset(clip, path);
            else
                EditorUtility.SetDirty(clip);
            return clip;
        }

        static LeafMotion EnsureLeafPrefab()
        {
            string path = $"{Root}/Prefabs/Minigames/Leaf.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing.GetComponent<LeafMotion>();

            var leaf = new GameObject("Leaf");
            var renderer = leaf.AddComponent<SpriteRenderer>();
            renderer.sprite = EnsureSprite("Leaf", 32, 32, 64f, PaintLeaf);
            renderer.sortingOrder = 5;
            leaf.AddComponent<LeafMotion>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(leaf, path);
            UnityEngine.Object.DestroyImmediate(leaf);
            return prefab.GetComponent<LeafMotion>();
        }

        static LeafCatchingConfig EnsureLeafConfig(string name, Action<LeafCatchingConfig> configure)
        {
            string path = $"{Root}/Data/Minigames/{name}.asset";
            var config = AssetDatabase.LoadAssetAtPath<LeafCatchingConfig>(path);
            if (config != null)
                return config;

            config = ScriptableObject.CreateInstance<LeafCatchingConfig>();
            configure(config);
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>
        /// Creates a placeholder sprite with a bottom-centre pivot if none exists yet.
        /// To use real art, overwrite the PNG and keep its .meta file.
        /// </summary>
        static Sprite EnsureSprite(string name, int width, int height, float pixelsPerUnit, Func<float, float, Color> paint)
        {
            string path = $"{Root}/Art/Sprites/{name}.png";
            if (!File.Exists(path))
            {
                WritePng(path, width, height, paint);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Rounded white square, nine-sliced so UI boxes of any size keep their corners.</summary>
        static Sprite EnsurePanelSprite()
        {
            const string name = "UI/Panel";
            Sprite sprite = EnsureSprite(name, 64, 64, 100f, PaintPanel);
            if (sprite.border != Vector4.zero)
                return sprite;

            string path = $"{Root}/Art/Sprites/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Creates a tiling placeholder texture if none exists yet.</summary>
        static Texture2D EnsureTexture(string name, int width, int height, Func<float, float, Color> paint)
        {
            string path = $"{Root}/Art/Textures/{name}.png";
            if (!File.Exists(path))
            {
                WritePng(path, width, height, paint);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Paints with 3x3 samples per pixel so shape edges come out smooth.
        static void WritePng(string path, int width, int height, Func<float, float, Color> paint)
        {
            const int samples = 3;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector4 sum = Vector4.zero;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            Color c = paint((x + (sx + 0.5f) / samples) / width, (y + (sy + 0.5f) / samples) / height);
                            sum += new Vector4(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        }
                    }
                    texture.SetPixel(x, y, sum.w > 0f
                        ? new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w, sum.w / (samples * samples))
                        : Color.clear);
                }
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        // ---------------------------------------------------------------- painters
        // u and v run 0..1 across the texture, v up.

        struct CharacterPalette
        {
            public Color Coat, Trousers, Scarf, Skin, Hair;
        }

        static readonly CharacterPalette PlayerPalette = new CharacterPalette
        {
            Coat = new Color(0.27f, 0.35f, 0.47f),
            Trousers = new Color(0.20f, 0.20f, 0.26f),
            Scarf = new Color(0.86f, 0.66f, 0.24f),
            Skin = new Color(0.93f, 0.78f, 0.64f),
            Hair = new Color(0.17f, 0.13f, 0.12f)
        };

        static readonly CharacterPalette CompanionPalette = new CharacterPalette
        {
            Coat = new Color(0.64f, 0.31f, 0.22f),
            Trousers = new Color(0.30f, 0.25f, 0.22f),
            Scarf = new Color(0.93f, 0.89f, 0.80f),
            Skin = new Color(0.88f, 0.70f, 0.56f),
            Hair = new Color(0.50f, 0.34f, 0.20f)
        };

        // Offsets from the standing pose, in pixels on the 128 x 256 canvas.
        struct CharacterPose
        {
            public float LeftLegX, LeftLegLift, RightLegX, RightLegLift, ArmSpread, ArmLift, Bob;
            public bool EyesClosed;
        }

        static readonly CharacterPose[] WalkPoses =
        {
            new CharacterPose { LeftLegX = -8f, RightLegX = 8f },
            new CharacterPose { RightLegLift = 10f, Bob = 3f },
            new CharacterPose { LeftLegX = 4f, RightLegX = -4f },
            new CharacterPose { LeftLegLift = 10f, Bob = 3f }
        };

        static readonly CharacterPose JumpPose = new CharacterPose
        {
            LeftLegX = 2f, RightLegX = -2f, LeftLegLift = 18f, RightLegLift = 12f, ArmLift = 24f
        };

        static readonly CharacterPose FallPose = new CharacterPose
        {
            LeftLegX = -6f, RightLegX = 6f, LeftLegLift = 4f, RightLegLift = 4f, ArmSpread = 5f, ArmLift = 12f
        };

        static Color PaintCharacter(float u, float v, CharacterPalette palette) =>
            PaintCharacter(u, v, palette, default);

        // A simple figure facing right, drawn on a 128 x 256 canvas.
        static Color PaintCharacter(float u, float v, CharacterPalette palette, CharacterPose pose)
        {
            float x = (u - 0.5f) * 128f, y = v * 256f;
            float bodyY = y - pose.Bob;
            float armY = bodyY - pose.ArmLift;

            bool eye = pose.EyesClosed ? InBox(x, bodyY, 10f, 18f, 201.5f, 204f, 1.2f) : InCircle(x, bodyY, 14f, 203f, 3f);
            if (eye)
                return new Color(0.12f, 0.10f, 0.10f);
            if (InCircle(x, bodyY, -3f, 207f, 32f) && (bodyY > 213f || x < -14f))
                return palette.Hair;
            if (InCircle(x, bodyY, 0f, 200f, 29f))
                return palette.Skin;
            if (InBox(x, bodyY, -21f, 21f, 158f, 176f, 7f))
                return palette.Scarf;
            if (InBox(x, bodyY, -25f, 25f, 84f, 170f, 12f))
                return palette.Coat;
            if (InBox(x + pose.ArmSpread, armY, -34f, -22f, 98f, 166f, 6f) ||
                InBox(x - pose.ArmSpread, armY, 22f, 34f, 98f, 166f, 6f))
                return Shade(palette.Coat, 0.82f);

            float leftX = x - pose.LeftLegX, rightX = x - pose.RightLegX;
            if (InBox(leftX, y - pose.LeftLegLift, -17f, 3f, 0f, 12f, 5f) ||
                InBox(rightX, y - pose.RightLegLift, 4f, 24f, 0f, 12f, 5f))
                return Shade(palette.Trousers, 0.6f);
            if (InBox(leftX, y, -16f, -3f, 6f + pose.LeftLegLift, 96f + pose.Bob, 5f) ||
                InBox(rightX, y, 3f, 16f, 6f + pose.RightLegLift, 96f + pose.Bob, 5f))
                return palette.Trousers;
            return Color.clear;
        }

        static Color PaintGrass(float u, float v)
        {
            float n = 0.5f * Noise(u, v, 8, 8, 1) + 0.3f * Noise(u, v, 32, 32, 2) + 0.2f * Noise(u, v, 128, 128, 3);
            Color grass = Color.Lerp(new Color(0.40f, 0.45f, 0.21f), new Color(0.68f, 0.67f, 0.34f), n);
            // Scattered fallen leaves.
            float leaf = Mathf.InverseLerp(0.84f, 0.92f, Noise(u, v, 64, 64, 4));
            return Color.Lerp(grass, new Color(0.80f, 0.42f, 0.16f), leaf * 0.7f);
        }

        static Color PaintEarth(float u, float v)
        {
            // More cells vertically than horizontally gives flat, layered strata.
            float n = 0.6f * Noise(u, v, 6, 24, 5) + 0.4f * Noise(u, v, 48, 96, 6);
            Color earth = Color.Lerp(new Color(0.29f, 0.20f, 0.14f), new Color(0.47f, 0.35f, 0.25f), n);
            float pebble = Mathf.InverseLerp(0.86f, 0.92f, Noise(u, v, 40, 40, 7));
            return Color.Lerp(earth, new Color(0.60f, 0.52f, 0.44f), pebble * 0.6f);
        }

        static Color PaintBark(float u, float v)
        {
            // Many cells across and few along the trunk gives long vertical ridges.
            float n = 0.6f * Noise(u, v, 48, 3, 8) + 0.4f * Noise(u, v, 96, 10, 9);
            return Color.Lerp(new Color(0.19f, 0.12f, 0.09f), new Color(0.46f, 0.32f, 0.22f), n);
        }

        // Sunset panorama. The texture's vertical middle is the horizon; elevation is in degrees.
        static Color PaintSky(float u, float v)
        {
            float elevation = (v - 0.5f) * 180f;
            Color sky = Color.Lerp(Sky, new Color(0.98f, 0.56f, 0.40f), Ramp(0f, 9f, elevation));
            sky = Color.Lerp(sky, new Color(0.62f, 0.44f, 0.58f), Ramp(6f, 24f, elevation));
            sky = Color.Lerp(sky, new Color(0.27f, 0.30f, 0.52f), Ramp(18f, 60f, elevation));

            // Long, thin clouds catching the last light.
            float cloud = 0.6f * Noise(u, v, 24, 60, 10) + 0.4f * Noise(u, v, 48, 120, 11);
            cloud = Ramp(0.52f, 0.72f, cloud);
            float band = Ramp(2f, 5f, elevation) * (1f - Ramp(16f, 28f, elevation));
            return Color.Lerp(sky, new Color(1f, 0.80f, 0.62f), cloud * band * 0.7f);
        }

        static Color PaintSunDisc(float u, float v)
        {
            float distance = new Vector2(u - 0.5f, v - 0.5f).magnitude;
            return new Color(1f, 0.95f, 0.72f, 1f - Ramp(0.44f, 0.5f, distance));
        }

        static Color PaintSunGlow(float u, float v)
        {
            float distance = new Vector2(u - 0.5f, v - 0.5f).magnitude;
            float falloff = Mathf.Pow(1f - Mathf.Clamp01(distance / 0.5f), 2.2f);
            return new Color(1f, 0.90f, 0.62f, falloff * 0.8f);
        }

        static Color PaintPanel(float u, float v) =>
            InBox(u * 64f, v * 64f, 0f, 64f, 0f, 64f, 18f) ? Color.white : Color.clear;

        static Color PaintLeaf(float u, float v)
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            bool inside = Mathf.Abs(x) / 0.55f + Mathf.Abs(y) / 0.95f < 1f;
            return inside ? new Color(0.86f, 0.36f, 0.12f) : Color.clear;
        }

        static bool InCircle(float x, float y, float centreX, float centreY, float radius)
        {
            float dx = x - centreX, dy = y - centreY;
            return dx * dx + dy * dy < radius * radius;
        }

        // Rounded rectangle.
        static bool InBox(float x, float y, float minX, float maxX, float minY, float maxY, float radius)
        {
            float dx = Mathf.Max(minX + radius - x, 0f, x - (maxX - radius));
            float dy = Mathf.Max(minY + radius - y, 0f, y - (maxY - radius));
            return dx * dx + dy * dy < radius * radius;
        }

        // 0 below edge0, 1 above edge1, smooth in between.
        static float Ramp(float edge0, float edge1, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, value));

        static Color Shade(Color color, float amount) =>
            new Color(color.r * amount, color.g * amount, color.b * amount, 1f);

        // Value noise that wraps at the texture edges, so the textures tile.
        static float Noise(float u, float v, int cellsX, int cellsY, int seed)
        {
            float x = u * cellsX, y = v * cellsY;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0f, 1f, x - x0), fy = Mathf.SmoothStep(0f, 1f, y - y0);
            float bottom = Mathf.Lerp(Hash(x0, y0, cellsX, cellsY, seed), Hash(x0 + 1, y0, cellsX, cellsY, seed), fx);
            float top = Mathf.Lerp(Hash(x0, y0 + 1, cellsX, cellsY, seed), Hash(x0 + 1, y0 + 1, cellsX, cellsY, seed), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        static float Hash(int x, int y, int cellsX, int cellsY, int seed)
        {
            x = (x % cellsX + cellsX) % cellsX;
            y = (y % cellsY + cellsY) % cellsY;
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // ---------------------------------------------------------------- helpers

        static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite)
        {
            var spriteObject = new GameObject(name);
            spriteObject.transform.SetParent(parent, false);
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            return renderer;
        }

        static void AddMesh(Transform parent, string name, Mesh mesh, Vector3 localPosition, Vector3 scale, Material material)
        {
            var meshObject = new GameObject(name);
            meshObject.transform.SetParent(parent, false);
            meshObject.transform.localPosition = localPosition;
            meshObject.transform.localScale = scale;
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            meshObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            meshObject.isStatic = true;
        }

        static void AddPrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            // Props are scenery only. The player follows the hill collider.
            UnityEngine.Object.DestroyImmediate(primitive.GetComponent<Collider>());
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localScale = scale;
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;
            primitive.isStatic = true;
        }

        static void AddToBuildSettings(string scenePath, bool first)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            var entry = new EditorBuildSettingsScene(scenePath, true);
            if (first)
                scenes.Insert(0, entry);
            else
                scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void Set(UnityEngine.Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");

            switch (value)
            {
                case UnityEngine.Object reference: property.objectReferenceValue = reference; break;
                case string text: property.stringValue = text; break;
                case float number: property.floatValue = number; break;
                case bool flag: property.boolValue = flag; break;
                case Vector3 vector: property.vector3Value = vector; break;
                default: throw new ArgumentException($"Unsupported value type for '{field}'.");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(UnityEngine.Object target, string field, int index)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).enumValueIndex = index;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
