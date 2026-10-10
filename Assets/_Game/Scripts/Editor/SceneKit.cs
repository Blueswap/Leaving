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
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

namespace Leaving.EditorTools
{
    /// <summary>The player object and the parts of it other scene pieces need.</summary>
    internal sealed class PlayerRig
    {
        public GameObject Root;
        public PlayerMovement Movement;
        public BoxCollider CatchZone;
        public Transform CameraTarget;
    }

    /// <summary>
    /// Scene pieces, placeholder assets and helpers shared by every chapter's scene builder.
    /// Existing assets are kept, so placeholder art can be replaced without a builder overwriting it.
    /// </summary>
    internal static class SceneKit
    {
        internal const string Root = "Assets/_Game";
        internal const string InputPath = Root + "/Input/LeavingInput.inputactions";
        internal const string YarnProjectPath = Root + "/Dialogue/Leaving.yarnproject";
        internal const string DialoguePrefabPath = "Packages/dev.yarnspinner.unity/Prefabs/Dialogue System.prefab";

        // Sky colour at the horizon.
        internal static readonly Color Sky = new Color(1f, 0.76f, 0.44f);
        internal static readonly Color PanelColor = new Color(0.10f, 0.08f, 0.07f, 0.86f);
        internal static readonly Color Cream = new Color(0.97f, 0.93f, 0.86f);
        internal static readonly Color Ink = new Color(0.16f, 0.12f, 0.10f);

        // ---------------------------------------------------------------- scene pieces

        /// <summary>Opens a new empty scene. False if the user cancelled saving the open one.</summary>
        internal static bool TryBeginScene(out Scene scene)
        {
            scene = default;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            foreach (string folder in new[] { "Input", "Art/Materials", "Art/Sprites/Characters", "Art/Textures", "Art/Sprites/Background", "Art/Sprites/UI", "Art/Animations/Player", "Art/Animations/Companion", "Art/Environments",
                         "Prefabs/Minigames", "Data/Minigames", "Scenes/Tests" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();

            // Assets are loaded after the new scene opens: opening a scene unloads unreferenced assets.
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return true;
        }

        internal static void FinishScene(Scene scene, string scenePath)
        {
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {scenePath}");
        }

        internal static void BuildLighting(Material sky, Color ambient, Color sunColor, float sunIntensity, Vector3 sunEuler)
        {
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            // No fog: the backdrop is hundreds of units away and would wash out.
            RenderSettings.fog = false;

            var lightObject = new GameObject("Sun Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = sunColor;
            light.intensity = sunIntensity;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(sunEuler);
        }

        internal static PlayerRig BuildPlayer(InputActionAsset input, Vector3 position)
        {
            var player = new GameObject("Player");
            player.transform.position = position;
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

            return new PlayerRig { Root = player, Movement = movement, CatchZone = catchZone, CameraTarget = cameraTarget.transform };
        }

        internal static LeafCatchingMinigame BuildLeafCatching(float centreX, float groundY, BoxCollider catchZone, InputActionAsset input)
        {
            var leafRoot = new GameObject("LeafCatching");
            var canopy = new GameObject("CanopyCenter");
            canopy.transform.SetParent(leafRoot.transform, false);
            canopy.transform.position = new Vector3(centreX, groundY + 6f, 0f);
            var groundLine = new GameObject("GroundLine");
            groundLine.transform.SetParent(leafRoot.transform, false);
            groundLine.transform.position = new Vector3(centreX, groundY + 0.15f, 0f);

            var spawner = leafRoot.AddComponent<LeafSpawner>();
            Set(spawner, "leafPrefab", EnsureLeafPrefab());
            Set(spawner, "canopyCenter", canopy.transform);
            Set(spawner, "groundLine", groundLine.transform);

            var minigame = leafRoot.AddComponent<LeafCatchingMinigame>();
            Set(minigame, "spawner", spawner);
            Set(minigame, "catchZone", catchZone);
            Set(minigame, "actions", input);
            return minigame;
        }

        internal static LeafCatchingConfig EnsureChapter3LeafConfig() =>
            EnsureLeafConfig("LeafCatching_Ch3", c =>
            {
                c.spawnInterval = 1.6f;
                c.fallSpeed = 1.8f;
                c.windStrength = 0.9f;
                c.targetCount = 6;
                c.timeLimit = 40f;
                c.companionCalloutsEnabled = false;
            });

        internal static Interactor AddInteractor(GameObject player, InputActionAsset input, DialogueBridge bridge, InteractPrompt prompt)
        {
            var interactor = player.AddComponent<Interactor>();
            Set(interactor, "actions", input);
            Set(interactor, "dialogue", bridge);
            Set(interactor, "prompt", prompt);
            return interactor;
        }

        /// <summary>Someone, standing still, facing left.</summary>
        internal static Interactable AddCompanion(Transform parent, Vector3 localPosition, string node)
        {
            var companion = new GameObject("Companion");
            companion.transform.SetParent(parent, false);
            companion.transform.localPosition = localPosition;
            SpriteRenderer companionSprite = AddSprite(companion.transform, "Sprite",
                EnsureSprite("Characters/Companion", 128, 256, 146f, (u, v) => PaintCharacter(u, v, CompanionPalette)));
            companionSprite.flipX = true;
            companionSprite.gameObject.AddComponent<Animator>().runtimeAnimatorController = EnsureCompanionAnimator();
            return AddInteractable(companion, "Talk", node, 1f, 2f);
        }

        /// <summary>A maple of primitives, its trunk base at the given position.</summary>
        internal static void AddMaple(Transform parent, Vector3 localPosition)
        {
            var tree = new GameObject("MapleTree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPosition;
            Material bark = EnsureMaterial("Bark", new Color(0.33f, 0.22f, 0.16f), EnsureTexture("Bark", 256, 256, PaintBark), 2f);
            Material leavesA = EnsureMaterial("MapleRed", new Color(0.80f, 0.27f, 0.14f));
            Material leavesB = EnsureMaterial("MapleOrange", new Color(0.91f, 0.50f, 0.15f));
            AddPrimitive(tree.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 2.2f, 0f), new Vector3(0.7f, 2.2f, 0.7f), bark);
            AddPrimitive(tree.transform, "Canopy1", PrimitiveType.Sphere, new Vector3(0f, 6f, 0f), new Vector3(6f, 4f, 5f), leavesA);
            AddPrimitive(tree.transform, "Canopy2", PrimitiveType.Sphere, new Vector3(-2.6f, 5.2f, -0.4f), new Vector3(4.2f, 3f, 4f), leavesB);
            AddPrimitive(tree.transform, "Canopy3", PrimitiveType.Sphere, new Vector3(2.4f, 5.4f, 0.3f), new Vector3(4f, 3.2f, 4f), leavesB);
            AddPrimitive(tree.transform, "Canopy4", PrimitiveType.Sphere, new Vector3(-0.6f, 7.2f, 0.4f), new Vector3(3.6f, 2.6f, 3.4f), leavesA);
        }

        /// <summary>Bench parts under an interactable spot, set back from the walking plane.</summary>
        internal static void AddBench(Transform parent)
        {
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            AddPrimitive(parent, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.55f, 1.2f), new Vector3(2.2f, 0.12f, 0.6f), wood);
            AddPrimitive(parent, "Back", PrimitiveType.Cube, new Vector3(0f, 0.95f, 1.46f), new Vector3(2.2f, 0.5f, 0.08f), wood);
            AddPrimitive(parent, "LegLeft", PrimitiveType.Cube, new Vector3(-0.9f, 0.27f, 1.2f), new Vector3(0.12f, 0.55f, 0.5f), wood);
            AddPrimitive(parent, "LegRight", PrimitiveType.Cube, new Vector3(0.9f, 0.27f, 1.2f), new Vector3(0.12f, 0.55f, 0.5f), wood);
        }

        internal static Interactable AddInteractable(GameObject target, string prompt, string node, float radius, float promptHeight)
        {
            var interactable = target.AddComponent<Interactable>();
            Set(interactable, "prompt", prompt);
            Set(interactable, "yarnNode", node);
            Set(interactable, "radius", radius);
            Set(interactable, "promptOffset", new Vector3(0f, promptHeight, 0f));
            return interactable;
        }

        internal static void AddToBuildSettingsAfter(string scenePath, string afterPath)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            int index = scenes.FindIndex(s => s.path == afterPath);
            scenes.Insert(index < 0 ? scenes.Count : index + 1, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        internal static Material EnsureSkyMaterial(string name, Func<float, float, Color> paint)
        {
            // The texture is ensured first so a deleted PNG is repainted even when the material exists.
            Texture2D texture = EnsureTexture(name, 1024, 512, paint);

            string path = $"{Root}/Art/Materials/{name}.mat";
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

        internal static CinemachineCamera BuildCamera(Transform target)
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
            return follow;
        }

        internal static DialogueBridge BuildDialogue(PlayerMovement player, MinigameController controller, ChapterState chapter)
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

        internal static Canvas BuildCanvas()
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
        internal static InteractPrompt BuildPrompt(Transform canvas)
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

        internal static void BuildLeafHud(Transform canvas, LeafCatchingMinigame minigame)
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
        internal static RectTransform AddPanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 dimensions, Color color)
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

        internal static TMP_Text AddText(Transform parent, string name, float size, TextAlignmentOptions alignment,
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

        internal static InputActionAsset EnsureInputAsset()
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

        internal static InputActionReference FindActionReference(string actionName)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(InputPath))
                if (asset is InputActionReference reference && reference.action.name == actionName)
                    return reference;
            throw new ArgumentException($"No action '{actionName}' in {InputPath}.");
        }

        internal static Material EnsureMaterial(string name, Color color, Texture2D texture = null, float tilingX = 1f)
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

        internal static Material EnsureUnlitMaterial(string name, Color color)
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

        // A pitched roof one unit wide, deep and tall, with its ridge along X.
        internal static Mesh EnsureRoofMesh()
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

        /// <summary>
        /// Animator controller with Idle, Walk, Jump and Fall states, each playing a placeholder clip.
        /// PlayerAnimation chooses the state, so the controller has no transitions.
        /// </summary>
        internal static RuntimeAnimatorController EnsurePlayerAnimator()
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
        internal static RuntimeAnimatorController EnsureCompanionAnimator()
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

        internal static AnimatorState AddState(AnimatorStateMachine states, string name, AnimationClip clip)
        {
            AnimatorState state = states.AddState(name);
            state.motion = clip;
            return state;
        }

        /// <summary>
        /// Creates a looping sprite-swap clip if none exists yet.
        /// An existing clip is kept, unless one of its frames points at a sprite that no longer exists.
        /// </summary>
        internal static AnimationClip EnsureClip(string character, string name, float frameRate, params Sprite[] frames)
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

        internal static LeafMotion EnsureLeafPrefab()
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

        internal static LeafCatchingConfig EnsureLeafConfig(string name, Action<LeafCatchingConfig> configure)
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
        internal static Sprite EnsureSprite(string name, int width, int height, float pixelsPerUnit, Func<float, float, Color> paint)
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
        internal static Sprite EnsurePanelSprite()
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
        internal static Texture2D EnsureTexture(string name, int width, int height, Func<float, float, Color> paint)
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
        internal static void WritePng(string path, int width, int height, Func<float, float, Color> paint)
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

        internal struct CharacterPalette
        {
            public Color Coat, Trousers, Scarf, Skin, Hair;
        }

        internal static readonly CharacterPalette PlayerPalette = new CharacterPalette
        {
            Coat = new Color(0.27f, 0.35f, 0.47f),
            Trousers = new Color(0.20f, 0.20f, 0.26f),
            Scarf = new Color(0.86f, 0.66f, 0.24f),
            Skin = new Color(0.93f, 0.78f, 0.64f),
            Hair = new Color(0.17f, 0.13f, 0.12f)
        };

        internal static readonly CharacterPalette CompanionPalette = new CharacterPalette
        {
            Coat = new Color(0.64f, 0.31f, 0.22f),
            Trousers = new Color(0.30f, 0.25f, 0.22f),
            Scarf = new Color(0.93f, 0.89f, 0.80f),
            Skin = new Color(0.88f, 0.70f, 0.56f),
            Hair = new Color(0.50f, 0.34f, 0.20f)
        };

        // Offsets from the standing pose, in pixels on the 128 x 256 canvas.
        internal struct CharacterPose
        {
            public float LeftLegX, LeftLegLift, RightLegX, RightLegLift, ArmSpread, ArmLift, Bob;
            public bool EyesClosed;
        }

        internal static readonly CharacterPose[] WalkPoses =
        {
            new CharacterPose { LeftLegX = -8f, RightLegX = 8f },
            new CharacterPose { RightLegLift = 10f, Bob = 3f },
            new CharacterPose { LeftLegX = 4f, RightLegX = -4f },
            new CharacterPose { LeftLegLift = 10f, Bob = 3f }
        };

        internal static readonly CharacterPose JumpPose = new CharacterPose
        {
            LeftLegX = 2f, RightLegX = -2f, LeftLegLift = 18f, RightLegLift = 12f, ArmLift = 24f
        };

        internal static readonly CharacterPose FallPose = new CharacterPose
        {
            LeftLegX = -6f, RightLegX = 6f, LeftLegLift = 4f, RightLegLift = 4f, ArmSpread = 5f, ArmLift = 12f
        };

        internal static Color PaintCharacter(float u, float v, CharacterPalette palette) =>
            PaintCharacter(u, v, palette, default);

        // A simple figure facing right, drawn on a 128 x 256 canvas.
        internal static Color PaintCharacter(float u, float v, CharacterPalette palette, CharacterPose pose)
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

        internal static Color PaintGrass(float u, float v)
        {
            float n = 0.5f * Noise(u, v, 8, 8, 1) + 0.3f * Noise(u, v, 32, 32, 2) + 0.2f * Noise(u, v, 128, 128, 3);
            Color grass = Color.Lerp(new Color(0.40f, 0.45f, 0.21f), new Color(0.68f, 0.67f, 0.34f), n);
            // Scattered fallen leaves.
            float leaf = Mathf.InverseLerp(0.84f, 0.92f, Noise(u, v, 64, 64, 4));
            return Color.Lerp(grass, new Color(0.80f, 0.42f, 0.16f), leaf * 0.7f);
        }

        internal static Color PaintEarth(float u, float v)
        {
            // More cells vertically than horizontally gives flat, layered strata.
            float n = 0.6f * Noise(u, v, 6, 24, 5) + 0.4f * Noise(u, v, 48, 96, 6);
            Color earth = Color.Lerp(new Color(0.29f, 0.20f, 0.14f), new Color(0.47f, 0.35f, 0.25f), n);
            float pebble = Mathf.InverseLerp(0.86f, 0.92f, Noise(u, v, 40, 40, 7));
            return Color.Lerp(earth, new Color(0.60f, 0.52f, 0.44f), pebble * 0.6f);
        }

        internal static Color PaintBark(float u, float v)
        {
            // Many cells across and few along the trunk gives long vertical ridges.
            float n = 0.6f * Noise(u, v, 48, 3, 8) + 0.4f * Noise(u, v, 96, 10, 9);
            return Color.Lerp(new Color(0.19f, 0.12f, 0.09f), new Color(0.46f, 0.32f, 0.22f), n);
        }

        // Sunset panorama. The texture's vertical middle is the horizon; elevation is in degrees.
        internal static Color PaintSky(float u, float v)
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

        internal static Color PaintSunDisc(float u, float v)
        {
            float distance = new Vector2(u - 0.5f, v - 0.5f).magnitude;
            return new Color(1f, 0.95f, 0.72f, 1f - Ramp(0.44f, 0.5f, distance));
        }

        internal static Color PaintSunGlow(float u, float v)
        {
            float distance = new Vector2(u - 0.5f, v - 0.5f).magnitude;
            float falloff = Mathf.Pow(1f - Mathf.Clamp01(distance / 0.5f), 2.2f);
            return new Color(1f, 0.90f, 0.62f, falloff * 0.8f);
        }

        internal static Color PaintPanel(float u, float v) =>
            InBox(u * 64f, v * 64f, 0f, 64f, 0f, 64f, 18f) ? Color.white : Color.clear;

        internal static Color PaintLeaf(float u, float v)
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            bool inside = Mathf.Abs(x) / 0.55f + Mathf.Abs(y) / 0.95f < 1f;
            return inside ? new Color(0.86f, 0.36f, 0.12f) : Color.clear;
        }

        internal static bool InCircle(float x, float y, float centreX, float centreY, float radius)
        {
            float dx = x - centreX, dy = y - centreY;
            return dx * dx + dy * dy < radius * radius;
        }

        // Rounded rectangle.
        internal static bool InBox(float x, float y, float minX, float maxX, float minY, float maxY, float radius)
        {
            float dx = Mathf.Max(minX + radius - x, 0f, x - (maxX - radius));
            float dy = Mathf.Max(minY + radius - y, 0f, y - (maxY - radius));
            return dx * dx + dy * dy < radius * radius;
        }

        // 0 below edge0, 1 above edge1, smooth in between.
        internal static float Ramp(float edge0, float edge1, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, value));

        internal static Color Shade(Color color, float amount) =>
            new Color(color.r * amount, color.g * amount, color.b * amount, 1f);

        // Value noise that wraps at the texture edges, so the textures tile.
        internal static float Noise(float u, float v, int cellsX, int cellsY, int seed)
        {
            float x = u * cellsX, y = v * cellsY;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0f, 1f, x - x0), fy = Mathf.SmoothStep(0f, 1f, y - y0);
            float bottom = Mathf.Lerp(Hash(x0, y0, cellsX, cellsY, seed), Hash(x0 + 1, y0, cellsX, cellsY, seed), fx);
            float top = Mathf.Lerp(Hash(x0, y0 + 1, cellsX, cellsY, seed), Hash(x0 + 1, y0 + 1, cellsX, cellsY, seed), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        internal static float Hash(int x, int y, int cellsX, int cellsY, int seed)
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

        internal static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite)
        {
            var spriteObject = new GameObject(name);
            spriteObject.transform.SetParent(parent, false);
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            return renderer;
        }

        internal static void AddMesh(Transform parent, string name, Mesh mesh, Vector3 localPosition, Vector3 scale, Material material)
        {
            var meshObject = new GameObject(name);
            meshObject.transform.SetParent(parent, false);
            meshObject.transform.localPosition = localPosition;
            meshObject.transform.localScale = scale;
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            meshObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            meshObject.isStatic = true;
        }

        internal static GameObject AddPrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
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
            return primitive;
        }

        internal static void AddToBuildSettings(string scenePath, bool first)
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

        internal static void Set(UnityEngine.Object target, string field, object value)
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

        internal static void SetEnum(UnityEngine.Object target, string field, int index)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).enumValueIndex = index;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
