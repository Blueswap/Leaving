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

        static readonly Color Sky = new Color(0.98f, 0.84f, 0.64f);

        [MenuItem("Leaving/Build/Chapter 1 Scene")]
        public static void BuildChapter1() => Build(Chapter1ScenePath, false);

        [MenuItem("Leaving/Build/Leaf Catching Test Scene")]
        public static void BuildLeafCatchingTest() => Build(TestScenePath, true);

        static void Build(string scenePath, bool testScene)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            foreach (string folder in new[] { "Input", "Art/Materials", "Art/Sprites/Characters", "Art/Textures", "Art/Animations/Player", "Art/Environments",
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
                EnsureSprite("Characters/Companion", 128, 256, 146f, (u, v) => PaintCharacter(u, v, CompanionPalette))).flipX = true;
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
            string path = $"{Root}/Art/Materials/Sky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            // Latitude-longitude panorama: the texture's vertical middle is the horizon.
            material = new Material(Shader.Find("Skybox/Panoramic"));
            material.SetTexture("_MainTex", EnsureTexture("Sky", 1024, 512, PaintSky));
            material.SetFloat("_Mapping", 1f);
            material.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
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

            AnimationClip idleClip = EnsureClip("Player_Idle", idle);
            AnimationClip walkClip = EnsureClip("Player_Walk", walk);
            AnimationClip jumpClip = EnsureClip("Player_Jump", jump);
            AnimationClip fallClip = EnsureClip("Player_Fall", fall);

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

        static AnimatorState AddState(AnimatorStateMachine states, string name, AnimationClip clip)
        {
            AnimatorState state = states.AddState(name);
            state.motion = clip;
            return state;
        }

        /// <summary>
        /// Creates a looping sprite-swap clip at 8 frames per second if none exists yet.
        /// An existing clip is kept, unless one of its frames points at a sprite that no longer exists.
        /// </summary>
        static AnimationClip EnsureClip(string name, params Sprite[] frames)
        {
            const float frameRate = 8f;
            string path = $"{Root}/Art/Animations/Player/{name}.anim";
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

            if (InCircle(x, bodyY, 14f, 203f, 3f))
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

        static Color PaintSky(float u, float v)
        {
            float height = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.47f, 0.70f, v));
            Color sky = Color.Lerp(Sky, new Color(0.60f, 0.74f, 0.88f), height);

            float cloud = 0.6f * Noise(u, v, 24, 60, 10) + 0.4f * Noise(u, v, 48, 120, 11);
            cloud = Mathf.SmoothStep(0.52f, 0.72f, cloud);
            float band = Mathf.SmoothStep(0.50f, 0.54f, v) * (1f - Mathf.SmoothStep(0.62f, 0.72f, v));
            return Color.Lerp(sky, new Color(1f, 0.94f, 0.84f), cloud * band * 0.75f);
        }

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
