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

        static readonly Color Sky = new Color(0.96f, 0.80f, 0.62f);

        [MenuItem("Leaving/Build/Chapter 1 Scene")]
        public static void BuildChapter1() => Build(Chapter1ScenePath, false);

        [MenuItem("Leaving/Build/Leaf Catching Test Scene")]
        public static void BuildLeafCatchingTest() => Build(TestScenePath, true);

        static void Build(string scenePath, bool testScene)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            foreach (string folder in new[] { "Input", "Art/Materials", "Art/Sprites", "Art/Environments",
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
                EnsureSprite("Player", 64, 128, 72f, (x, y) => PaintPerson(x, y, new Color(0.24f, 0.30f, 0.42f))));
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
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.55f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 90f;

            var lightObject = new GameObject("Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.90f, 0.74f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(38f, -40f, 0f);
        }

        static void BuildCamera(Transform target)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CinemachineBrain>();

            var followObject = new GameObject("CM Follow");
            // Low and level, so the scene reads side-on and the ground fills the lower third.
            var follow = followObject.AddComponent<CinemachineCamera>();
            follow.Follow = target;
            LensSettings lens = follow.Lens;
            lens.FieldOfView = 40f;
            follow.Lens = lens;

            var body = followObject.AddComponent<CinemachineFollow>();
            body.FollowOffset = new Vector3(0f, 0.55f, -16f);
            body.TrackerSettings.PositionDamping = new Vector3(0.8f, 0.6f, 0f);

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
                EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f)),
                EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f))
            };
            hill.AddComponent<MeshCollider>().sharedMesh = hillMesh;
            hill.isStatic = true;

            // Maple tree, set back from the walking plane.
            var tree = new GameObject("MapleTree");
            tree.transform.SetParent(environment.transform);
            tree.transform.position = new Vector3(TreeX, PlateauY, 2.2f);
            Material bark = EnsureMaterial("Bark", new Color(0.33f, 0.22f, 0.16f));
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

            Material farHill = EnsureMaterial("FarHill", new Color(0.70f, 0.60f, 0.42f));
            AddPrimitive(environment.transform, "FarHill1", PrimitiveType.Sphere, new Vector3(-22f, -8f, 45f), new Vector3(70f, 30f, 30f), farHill);
            AddPrimitive(environment.transform, "FarHill2", PrimitiveType.Sphere, new Vector3(28f, -10f, 60f), new Vector3(90f, 36f, 30f), farHill);

            return PlateauY;
        }

        static void BuildInteractables(float groundY)
        {
            var companion = new GameObject("Companion");
            companion.transform.position = new Vector3(TreeX - 2.2f, groundY, 0.6f);
            AddSprite(companion.transform, "Sprite",
                EnsureSprite("Companion", 64, 128, 72f, (x, y) => PaintPerson(x, y, new Color(0.62f, 0.30f, 0.22f)))).flipX = true;
            AddInteractable(companion, "Talk", "Ch1_Opening", 1f, 2.2f);

            var tree = new GameObject("TreeInteractable");
            tree.transform.position = new Vector3(TreeX, groundY, 0f);
            AddInteractable(tree, "Look", "Ch1_Tree", 0.9f, 2.6f);

            var stone = new GameObject("StoneInteractable");
            stone.transform.position = new Vector3(-1.5f, groundY, 0f);
            AddInteractable(stone, "Look", "Ch1_Stone", 1f, 1.2f);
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

        static InteractPrompt BuildPrompt(Transform canvas)
        {
            TMP_Text text = AddText(canvas, "InteractPrompt", 34f, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(320f, 60f));
            var prompt = canvas.gameObject.AddComponent<InteractPrompt>();
            Set(prompt, "label", text.rectTransform);
            Set(prompt, "text", text);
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

            TMP_Text counter = AddText(root.transform, "Counter", 44f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -50f), new Vector2(520f, 70f));
            TMP_Text timer = AddText(root.transform, "Timer", 56f, TextAlignmentOptions.TopRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60f, -50f), new Vector2(240f, 80f));
            TMP_Text callout = AddText(root.transform, "Callout", 40f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(700f, 70f));
            TMP_Text result = AddText(root.transform, "Result", 72f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 120f));

            // The HUD script lives on the canvas so it stays enabled while its root is hidden.
            var hud = canvas.gameObject.AddComponent<LeafCatchingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            Set(hud, "counter", counter);
            Set(hud, "timer", timer);
            Set(hud, "callout", callout);
            Set(hud, "result", result);
        }

        static TMP_Text AddText(Transform parent, string name, float size, TextAlignmentOptions alignment,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 dimensions)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var rect = (RectTransform)textObject.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot == Vector2.zero && anchor == Vector2.zero ? new Vector2(0.5f, 0f) : pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(0.16f, 0.12f, 0.10f);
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

                InputAction interact = map.AddAction("Interact", InputActionType.Button);
                interact.AddBinding("<Keyboard>/e");
                interact.AddBinding("<Keyboard>/space");
                interact.AddBinding("<Gamepad>/buttonSouth");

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

        static Material EnsureMaterial(string name, Color color)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(material, path);
            return material;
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
            const float minX = -30f, maxX = 30f, step = 1f, nearZ = -1.5f, farZ = 30f, bottomY = -14f;
            int columns = Mathf.RoundToInt((maxX - minX) / step) + 1;
            var vertices = new Vector3[columns * 4];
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

            mesh = new Mesh { name = "Hill_Greybox", vertices = vertices, subMeshCount = 2 };
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(face, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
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

        /// <summary>Creates a placeholder sprite with a bottom-centre pivot if none exists yet.</summary>
        static Sprite EnsureSprite(string name, int width, int height, float pixelsPerUnit, Func<float, float, Color> paint)
        {
            string path = $"{Root}/Art/Sprites/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        texture.SetPixel(x, y, paint((x + 0.5f) / width, (y + 0.5f) / height));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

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

        // u and v run 0..1 across the texture, v up.
        static Color PaintPerson(float u, float v, Color color)
        {
            const float aspect = 0.5f;
            float x = (u - 0.5f) * aspect;
            bool head = new Vector2(x, v - 0.86f).magnitude < 0.11f;
            // Body: a capsule from the feet to the shoulders.
            float clampedV = Mathf.Clamp(v, 0.12f, 0.62f);
            bool body = new Vector2(x, v - clampedV).magnitude < 0.12f;
            return head || body ? color : Color.clear;
        }

        static Color PaintLeaf(float u, float v)
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            bool inside = Mathf.Abs(x) / 0.55f + Mathf.Abs(y) / 0.95f < 1f;
            return inside ? new Color(0.86f, 0.36f, 0.12f) : Color.clear;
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
