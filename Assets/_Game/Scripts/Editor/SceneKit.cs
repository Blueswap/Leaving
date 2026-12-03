using System;
using System.IO;
using Leaving.Cameras;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.LeafCatching;
using Leaving.Minigames.MapTracing;
using Leaving.Minigames.StoneSkipping;
using Leaving.Player;
using Leaving.UI;
using Leaving.World;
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

    /// <summary>Everything a chapter made of areas has, whatever its location.</summary>
    internal sealed class ChapterRig
    {
        public PlayerRig Player;
        public CinemachineCamera Follow;
        public ChapterState Chapter;
        public MinigameController Controller;
        public Canvas Canvas;
        public DialogueBridge Bridge;
        public AreaManager Areas;
        public ChapterTransition Transition;
        public SetPieceCommands SetPieces;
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
            PaintKit.SetSceneLight(ambient, sunColor, sunIntensity);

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
            CharacterKit.Rig hare = CharacterKit.BuildHare(player.transform);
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
            Set(movement, "rig", hare.Root);
            Set(movement, "forwardAnchor", catchZoneObject.transform);

            // The narrator acts in conversations as "Me" (<<act Me sigh>>, <<hug Me Someone>>).
            var actor = player.AddComponent<Actor>();
            Set(actor, "actorName", "Me");
            Set(actor, "animator", hare.Animator);
            Set(actor, "rig", hare.Root);
            Set(actor, "movement", movement);

            var animation = player.AddComponent<PlayerAnimation>();
            Set(animation, "movement", movement);
            Set(animation, "animator", hare.Animator);
            Set(animation, "actor", actor);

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
            EnsureLeafConfig("LeafCatching_Ch3", "Ch3_Leaves", c =>
            {
                c.spawnInterval = 1.6f;
                c.fallSpeed = 1.8f;
                c.windStrength = 0.9f;
                c.targetCount = 6;
                c.timeLimit = 40f;
                c.companionCalloutsEnabled = false;
            });

        // ---------------------------------------------------------------- map-tracing

        static readonly Color PencilGrey = new Color(0.33f, 0.31f, 0.30f);

        internal static MapTracingConfig EnsureMapConfig()
        {
            string path = $"{Root}/Data/Minigames/MapTracing_Ch3.asset";
            var config = AssetDatabase.LoadAssetAtPath<MapTracingConfig>(path);
            if (config != null)
                return config;

            config = MapTracingConfig.CreateChapter3();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>
        /// The minigame (outside every area) and its HUD on the chapter canvas: a dimmed backdrop, the map sheet
        /// with its dotted guide, the pencil, the meter, the timer, a hint and the result.
        /// </summary>
        /// <summary>The map-tracing screen: see MapArt for the children's map and the desk it lies on.</summary>
        internal static MapTracingMinigame BuildMapTracing(ChapterRig rig, InputActionAsset input, MapTracingConfig config) =>
            MapArt.Build(rig, input, config);

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>A straight stroke between two points of a parent laid out from its bottom left.</summary>
        static void AddStroke(Transform parent, string name, Sprite sprite, Color color, Vector2 from, Vector2 to, float thickness)
        {
            Vector2 along = to - from;
            Image stroke = AddImage(parent, name, sprite, color, from, new Vector2(along.magnitude, thickness));
            stroke.rectTransform.pivot = new Vector2(0f, 0.5f);
            stroke.rectTransform.anchoredPosition = from;
            stroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
        }

        static readonly Vector2[] MapRoad =
        {
            new Vector2(150f, 640f), new Vector2(400f, 590f), new Vector2(680f, 500f), new Vector2(880f, 370f), new Vector2(1040f, 210f)
        };

        /// <summary>
        /// A child's pencil map of Chapter 3 on paper, in map units (1200 by 800): the road from the bus stop to the
        /// park, houses along the street, the mailbox, the gate, and the park with a tree bigger than the houses.
        /// </summary>
        internal static Color PaintMap(float u, float v)
        {
            float x = u * 1200f, y = v * 800f;
            Color paper = Shade(new Color(0.96f, 0.93f, 0.85f), 1f + (Noise(u, v, 120, 80, 7) - 0.5f) * 0.05f);

            bool ink =
                // Road edges either side of the route.
                Mathf.Abs(DistanceToPath(x, y, MapRoad) - 34f) < 1.6f ||
                // Bus stop: a pole and a round sign.
                Stroke(x, y, 150f, 660f, 150f, 742f, 2f) || Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(150f, 760f)) - 18f) < 2f ||
                // Mailbox on a post.
                BoxEdge(x, y, 388f, 412f, 640f, 668f, 2f) || Stroke(x, y, 400f, 615f, 400f, 640f, 2f) ||
                // Gate: two posts and three bars.
                Stroke(x, y, 655f, 525f, 655f, 585f, 2.5f) || Stroke(x, y, 705f, 525f, 705f, 585f, 2.5f) ||
                Stroke(x, y, 655f, 540f, 705f, 540f, 1.8f) || Stroke(x, y, 655f, 556f, 705f, 556f, 1.8f) ||
                Stroke(x, y, 655f, 572f, 705f, 572f, 1.8f) ||
                // Park fence, and the tree drawn huge.
                BoxEdge(x, y, 880f, 1160f, 110f, 430f, 2f) ||
                Stroke(x, y, 1030f, 210f, 1030f, 258f, 2.2f) || Stroke(x, y, 1050f, 210f, 1050f, 258f, 2.2f) ||
                Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(1040f, 340f)) - 85f) < 2.4f;

            for (int i = 0; i < 4 && !ink; i++)
            {
                // Houses along the street: a box and a pointed roof.
                float left = 270f + i * 95f, right = left + 60f, bottom = 670f + (i % 2) * 8f, top = bottom + 45f;
                ink = BoxEdge(x, y, left, right, bottom, top, 1.8f) ||
                      Stroke(x, y, left - 5f, top, (left + right) * 0.5f, top + 30f, 1.8f) ||
                      Stroke(x, y, right + 5f, top, (left + right) * 0.5f, top + 30f, 1.8f);
            }

            return ink ? Color.Lerp(paper, PencilGrey, 0.85f) : paper;
        }

        static float DistanceToPath(float x, float y, Vector2[] path)
        {
            var point = new Vector2(x, y);
            float best = float.MaxValue;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = path[i - 1], along = path[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, along) / along.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(point, a + along * t));
            }
            return best;
        }

        static bool Stroke(float x, float y, float ax, float ay, float bx, float by, float width)
        {
            var point = new Vector2(x, y);
            Vector2 a = new Vector2(ax, ay), along = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, along) / along.sqrMagnitude);
            return Vector2.Distance(point, a + along * t) < width;
        }

        static bool BoxEdge(float x, float y, float minX, float maxX, float minY, float maxY, float width) =>
            Stroke(x, y, minX, minY, maxX, minY, width) || Stroke(x, y, maxX, minY, maxX, maxY, width) ||
            Stroke(x, y, maxX, maxY, minX, maxY, width) || Stroke(x, y, minX, maxY, minX, minY, width);

        // ---------------------------------------------------------------- stone-skipping

        internal static StoneSkippingConfig EnsureStoneConfig()
        {
            string path = $"{Root}/Data/Minigames/StoneSkipping_Ch2.asset";
            var config = AssetDatabase.LoadAssetAtPath<StoneSkippingConfig>(path);
            if (config != null)
            {
                MigrateStoneConfig(config, "Ch2_Stones", c => c.ApplyChapter2());
                return config;
            }

            config = StoneSkippingConfig.CreateChapter2();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>
        /// Brings a config made before the three-throw rules up to date in place, keeping its asset and GUID: it gets the
        /// three layouts and scoring when it has none, and the talk prefix when that is empty.
        /// </summary>
        internal static void MigrateStoneConfig(StoneSkippingConfig config, string talkPrefix, Action<StoneSkippingConfig> apply)
        {
            bool changed = false;
            if (config.throws == null || config.throws.Count != StoneSkippingConfig.ThrowCount)
            {
                apply(config);
                changed = true;
            }
            if (string.IsNullOrEmpty(config.talkPrefix))
            {
                config.talkPrefix = talkPrefix;
                changed = true;
            }
            if (changed)
                EditorUtility.SetDirty(config);
        }

        /// <summary>
        /// The minigame and the side-on river it plays on: a stage below the area, hidden outside the minigame, with
        /// the bank on the left, the water running to the right with every obstacle in profile, a stand-in Someone,
        /// the stone, splash, aim line and throw camera. Obstacle X values in the config are measured from throwX.
        /// </summary>
        /// <summary>
        /// The stone-skipping river, cut open in section: the grassy bank (turf lip, soil, sinking into shadow), the
        /// bank shelving steeply down to a gravel bed scattered with pebbles and weed, the deep water behind lit in
        /// shafts from the surface, a see-through front so what lies under the water shows, and the moving surface.
        /// Positions are relative to the stage; x = 0 is the throw spot.
        /// </summary>
        static void BuildRiverSection(Transform set, float bankEdge, float waterLevel, float riverDepth)
        {
            Material grass = EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            // The same soil under the water, without a turf lip.
            Material riverSoil = EnsureMaterial("RiverSection", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            Material gravel = EnsureMaterial("RiverGravel", new Color(0.33f, 0.31f, 0.27f));
            float bedY = waterLevel - riverDepth;
            const float farZ = 14f, riverRight = 40f;

            // The bank, flat to its edge; then the bed, shelving down from the edge to the bottom and undulating.
            AddGround(set, "StoneStage_Bank", bankEdge - 30f, bankEdge, farZ, _ => 0f, grass, earth);
            float Bed(float x) => x < bankEdge + 1.2f
                ? Mathf.Lerp(0f, bedY, Mathf.SmoothStep(0f, 1f, (x - bankEdge) / 1.2f))
                : bedY + Mathf.Sin(x * 0.7f) * 0.12f + Mathf.Sin(x * 1.9f + 1f) * 0.06f;
            AddGround(set, "StoneStage_Bed", bankEdge, riverRight + bankEdge, farZ, Bed, gravel, riverSoil);

            // Water. Behind the flight line: the deep water seen from the side. In front: a see-through face over the
            // section, so the bed shows tinted. On top: the surface, seen almost edge-on.
            Color near = new Color(0.38f, 0.56f, 0.56f), far = new Color(0.96f, 0.80f, 0.64f), reflect = new Color(0.50f, 0.36f, 0.26f);
            Color deepest = new Color(0.10f, 0.20f, 0.22f);
            // The deep water starts inside the bank, so its end is never seen.
            float left = bankEdge - 0.6f, width = riverRight - left, middle = left + width * 0.5f;
            AddPrimitive(set, "DeepWater", PrimitiveType.Cube, new Vector3(middle, (waterLevel + bedY - 0.3f) * 0.5f, 1.5f + (farZ - 1.5f) * 0.5f),
                new Vector3(width, waterLevel - bedY + 0.3f, farZ - 1.5f), EnsureWaterMaterial("StageDeep", near, far, reflect, deepest));
            // The see-through front stops just under the lowest dip of the bed.
            float frontBottom = bedY - 0.2f, frontLeft = bankEdge;
            AddPrimitive(set, "WaterFront", PrimitiveType.Quad, new Vector3((frontLeft + riverRight) * 0.5f, (waterLevel + frontBottom) * 0.5f, -1.56f),
                new Vector3(riverRight - frontLeft, waterLevel - frontBottom, 1f), EnsureWaterMaterial("StageFront", near, far, reflect, deepest, 0.42f));
            AddPrimitive(set, "Surface", PrimitiveType.Cube, new Vector3(middle - 0.2f, waterLevel - 0.01f, (farZ - 1.56f) * 0.5f),
                new Vector3(width + 0.4f, 0.02f, farZ + 1.56f), EnsureWaterMaterial("StageSurface", near, far, reflect, deepest, 1f, 6f, 30f, 0.1f));

            // Pebbles on the bed, in front of and behind the flight line, and weed growing up from it.
            var random = new System.Random(71);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Material[] pebbles =
            {
                EnsureMaterial("Pebble", new Color(0.52f, 0.46f, 0.40f)), EnsureMaterial("RiverRock", new Color(0.42f, 0.41f, 0.40f)),
                EnsureMaterial("PebblePale", new Color(0.66f, 0.60f, 0.52f))
            };
            for (int i = 0; i < 46; i++)
            {
                float x = Next(bankEdge + 1.4f, riverRight - 2f), size = Next(0.12f, 0.42f);
                AddPrimitive(set, "Pebble", PrimitiveType.Sphere, new Vector3(x, Bed(x) + size * 0.15f, Next(-1.3f, 1.8f)),
                    new Vector3(size, size * Next(0.4f, 0.6f), size * Next(0.7f, 1f)), pebbles[random.Next(pebbles.Length)])
                    .transform.localRotation = Quaternion.Euler(0f, Next(0f, 180f), Next(-12f, 12f));
            }
            Material weed = EnsureMaterial("Waterweed", new Color(0.26f, 0.38f, 0.20f));
            Material weedPale = EnsureMaterial("WaterweedPale", new Color(0.40f, 0.48f, 0.26f));
            for (int clump = 0; clump < 9; clump++)
            {
                float x = Next(bankEdge + 2f, riverRight - 3f), z = Next(-1f, 2.4f);
                for (int blade = 0; blade < 4; blade++)
                {
                    float height = Next(0.5f, 1.5f), bx = x + Next(-0.25f, 0.25f);
                    AddPrimitive(set, "Weed", PrimitiveType.Cube, new Vector3(bx, Bed(bx) + height * 0.5f, z + Next(-0.1f, 0.1f)),
                        new Vector3(0.05f, height, 0.03f), blade % 2 == 0 ? weed : weedPale).transform.localRotation = Quaternion.Euler(0f, 0f, Next(-14f, 14f));
                }
            }

            // Reeds and tall grass along the top of the bank, and a few stones in the turf.
            Material reed = EnsureMaterial("Reed", new Color(0.58f, 0.54f, 0.28f));
            Material reedDark = EnsureMaterial("ReedDark", new Color(0.38f, 0.42f, 0.20f));
            for (int i = 0; i < 26; i++)
            {
                float x = Next(bankEdge - 2.6f, bankEdge + 0.1f), z = i % 3 == 0 ? Next(-1.3f, -0.6f) : Next(1.2f, 3f), height = Next(0.5f, 1.4f);
                AddPrimitive(set, "Reed", PrimitiveType.Cube, new Vector3(x, height * 0.5f, z), new Vector3(0.035f, height, 0.035f), i % 2 == 0 ? reed : reedDark)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, Next(-10f, 16f));
                if (i % 4 == 0)
                    AddPrimitive(set, "ReedHead", PrimitiveType.Capsule, new Vector3(x, height + 0.08f, z), new Vector3(0.07f, 0.12f, 0.07f),
                        EnsureMaterial("ReedHead", new Color(0.40f, 0.26f, 0.16f)));
            }
            for (int i = 0; i < 7; i++)
            {
                float size = Next(0.2f, 0.45f);
                AddPrimitive(set, "BankStone", PrimitiveType.Sphere, new Vector3(Next(-12f, bankEdge - 0.3f), size * 0.12f, Next(1.4f, 4f)),
                    new Vector3(size, size * 0.45f, size * 0.8f), pebbles[random.Next(pebbles.Length)]);
            }
            PaintKit.AddBush(set, "BankBush", new Vector3(-6.5f, 0f, 3.4f), 1.6f, 0.9f, new Color(0.50f, 0.48f, 0.22f), 3);
            PaintKit.AddBush(set, "BankBush", new Vector3(-3.4f, 0f, 4.2f), 1.1f, 0.7f, new Color(0.78f, 0.42f, 0.16f), 4);
        }

        /// <summary>Moves a group's pivot to a world point without moving any of its children.</summary>
        static void MovePivot(Transform group, Vector3 pivot)
        {
            var children = new Transform[group.childCount];
            var positions = new Vector3[group.childCount];
            for (int i = 0; i < children.Length; i++)
            {
                children[i] = group.GetChild(i);
                positions[i] = children[i].position;
            }
            group.position = pivot;
            for (int i = 0; i < children.Length; i++)
                children[i].position = positions[i];
        }

        internal static StoneSkippingMinigame BuildStoneSkipping(Transform area, float throwX, StoneSkippingConfig config,
            ChapterRig rig, InputActionAsset input)
        {
            // The stage keeps the area's X, so the player stays inside the area's walking bounds there. It sits deep
            // enough that none of the area's own scenery shows behind it.
            const float stageY = -1000f;
            const float bankEdge = 0.3f;     // where the bank ends and the water starts, from the throw spot
            const float waterLevel = -0.3f;  // the water's surface, below the top of the bank
            const float riverDepth = 2.2f;
            const float flightZ = 0.5f;
            const float demoOffset = -1f;    // Someone stands just behind the player
            float waterY = stageY + waterLevel;

            var root = new GameObject("StoneSkipping");
            root.transform.SetParent(area, false);
            root.transform.position = Vector3.zero;

            var stage = new GameObject("Stage");
            stage.transform.SetParent(root.transform, false);
            stage.transform.position = new Vector3(throwX, stageY, 0f);
            Transform set = stage.transform;

            BuildRiverSection(set, bankEdge, waterLevel, riverDepth);

            // The far bank and its trees, and hills behind.
            AddPrimitive(set, "FarBank", PrimitiveType.Cube, new Vector3(0f, -0.5f, 36f), new Vector3(200f, 2f, 30f),
                FieldKit.PatchworkMaterial());
            ScatterTrees(set, 33, 30, new Rect(-40f, 24f, 90f, 16f), _ => 0.5f, AutumnFoliage());
            // No sheaves or bales here: the world-space patchwork under this strip (z 21 to 51) is wheat, green and
            // pasture at both stages' x, with no stubble for them to stand on, and sheaves belong on stubble.
            AddDistantHills(set, EnsureMaterial("DistantHillFar", new Color(0.62f, 0.46f, 0.46f)),
                EnsureMaterial("DistantHillNear", new Color(0.50f, 0.36f, 0.34f)));

            // Someone stands beside the player for the throw, facing the river.
            var someone = new GameObject("Someone");
            someone.transform.SetParent(set, false);
            someone.transform.localPosition = new Vector3(demoOffset, 0f, 0f);
            // Sorted behind the player, who stands just in front of him.
            CharacterKit.BuildDeer(someone.transform, 0);

            var throwSpot = new GameObject("ThrowSpot").transform;
            throwSpot.SetParent(set, false);
            throwSpot.localPosition = Vector3.zero;
            var demoSpot = new GameObject("DemoSpot").transform;
            demoSpot.SetParent(set, false);
            demoSpot.localPosition = new Vector3(demoOffset, 0f, 0f);

            Material stoneMaterial = EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f));
            GameObject stone = AddPrimitive(root.transform, "Stone", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.06f, 0.16f), stoneMaterial);
            stone.isStatic = false;

            var splashObject = new GameObject("Splash");
            splashObject.transform.SetParent(root.transform, false);
            var splash = splashObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = splash.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.5f;
            main.startSpeed = 1.6f;
            main.startSize = 0.07f;
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.92f, 0.95f, 1f, 0.9f);
            ParticleSystem.EmissionModule emission = splash.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = splash.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.05f;
            splashObject.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            splashObject.GetComponent<ParticleSystemRenderer>().sharedMaterial = EnsureUnlitMaterial("Splash", new Color(0.92f, 0.95f, 1f));

            var flight = root.AddComponent<StoneFlight>();
            Set(flight, "stone", stone.transform);
            Set(flight, "splash", splash);
            Set(flight, "waterY", waterY);
            Set(flight, "flightZ", flightZ);

            // Obstacles on the flight line, one child each, in config order, drawn in profile.
            var obstacles = new GameObject("Obstacles");
            obstacles.transform.SetParent(root.transform, false);
            Material rock = EnsureMaterial("RiverRock", new Color(0.42f, 0.41f, 0.40f));
            Material wood = EnsureMaterial("Driftwood", new Color(0.50f, 0.40f, 0.30f));
            Material branch = EnsureMaterial("SunkBranch", new Color(0.22f, 0.17f, 0.13f));
            var layouts = new LayoutVisuals[config.throws.Count];
            for (int setup = 0; setup < config.throws.Count; setup++)
            {
                // One group per throw: the minigame shows the current throw's and hides the others.
                var group = new GameObject($"Setup{setup + 1}");
                group.transform.SetParent(obstacles.transform, false);
                var driftwood = new System.Collections.Generic.List<Transform>();
                for (int i = 0; i < config.throws[setup].obstacles.Count; i++)
                {
                    Obstacle obstacle = config.throws[setup].obstacles[i];
                    switch (obstacle.kind)
                    {
                        case ObstacleKind.Rock:
                            // A boulder whose top breaks the surface, as wide there as the obstacle, resting on a heap of
                            // smaller stones on the bed, with a pale line of broken water where it meets the surface.
                            // One child of Obstacles per obstacle, holding all its pieces.
                            Transform rockGroup = new GameObject("Rock").transform;
                            rockGroup.SetParent(group.transform, false);
                            GameObject boulder = AddPrimitive(rockGroup, "Boulder", PrimitiveType.Sphere,
                                new Vector3(throwX + obstacle.x, waterY - 0.25f, flightZ), new Vector3(obstacle.width * 1.4f, 1.1f, 0.8f), rock);
                            boulder.transform.rotation = Quaternion.Euler(0f, 0f, -8f);
                            AddPrimitive(boulder.transform, "Base", PrimitiveType.Sphere, new Vector3(0.15f, -1.15f, 0.1f), new Vector3(2.4f, 1.3f, 1.3f), rock)
                                .transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
                            AddPrimitive(boulder.transform, "Stone", PrimitiveType.Sphere, new Vector3(-0.9f, -1.6f, -0.2f), new Vector3(0.9f, 0.6f, 0.7f), rock);
                            AddPrimitive(boulder.transform, "Stone", PrimitiveType.Sphere, new Vector3(1.05f, -1.7f, -0.25f), new Vector3(0.7f, 0.45f, 0.6f),
                                EnsureMaterial("Pebble", new Color(0.52f, 0.46f, 0.40f)));
                            AddPrimitive(boulder.transform, "Moss", PrimitiveType.Sphere, new Vector3(-0.08f, 0.42f, -0.12f), new Vector3(0.8f, 0.22f, 0.8f),
                                EnsureMaterial("Moss", new Color(0.36f, 0.42f, 0.22f)));
                            AddPrimitive(rockGroup, "BrokenWater", PrimitiveType.Cube, new Vector3(throwX + obstacle.x, waterY + 0.01f, flightZ - 0.42f),
                                new Vector3(obstacle.width * 1.4f + 0.35f, 0.035f, 0.02f), EnsureUnlitMaterial("Foam", new Color(1f, 0.95f, 0.86f)));
                            MovePivot(rockGroup, boulder.transform.position);
                            break;
                        case ObstacleKind.Driftwood:
                            GameObject log = AddPrimitive(group.transform, "Driftwood", PrimitiveType.Capsule,
                                new Vector3(throwX + obstacle.startX, waterY + 0.05f, flightZ), new Vector3(0.24f, obstacle.width * 0.5f, 0.24f), wood);
                            log.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                            log.isStatic = false;
                            // A broken-off stub and a knot, so it reads as a branch and not a pill.
                            AddPrimitive(log.transform, "Stub", PrimitiveType.Cylinder, new Vector3(0.35f, 0.3f, 0f), new Vector3(0.35f, 0.18f, 0.35f), wood)
                                .transform.localRotation = Quaternion.Euler(0f, 0f, -55f);
                            AddPrimitive(log.transform, "Knot", PrimitiveType.Sphere, new Vector3(-0.3f, -0.25f, -0.4f), new Vector3(0.5f, 0.08f, 0.3f), branch);
                            driftwood.Add(log.transform);
                            break;
                        default:
                            // A sunken branch leaning up from the bed; its tip is the obstacle's top, just under the surface.
                            const float length = 2.4f, lean = 35f;
                            Vector3 tip = new Vector3(throwX + obstacle.x, waterY + obstacle.top - obstacle.width * 0.5f, flightZ);
                            Vector3 up = Quaternion.Euler(0f, 0f, lean) * Vector3.up;
                            Transform branchGroup = new GameObject("Branch").transform;
                            branchGroup.SetParent(group.transform, false);
                            GameObject limb = AddPrimitive(branchGroup, "Limb", PrimitiveType.Cylinder,
                                tip - up * length * 0.5f, new Vector3(obstacle.width, length * 0.5f, obstacle.width), branch);
                            limb.transform.rotation = Quaternion.Euler(0f, 0f, lean);
                            // Twigs forking off it, and weed caught on them.
                            Vector3 twigBase = tip - up * length * 0.55f;
                            AddPrimitive(branchGroup, "Twig", PrimitiveType.Cylinder, twigBase + Quaternion.Euler(0f, 0f, -20f) * Vector3.up * 0.35f,
                                new Vector3(obstacle.width * 0.5f, 0.38f, obstacle.width * 0.5f), branch).transform.rotation = Quaternion.Euler(0f, 0f, -20f);
                            Vector3 twigBase2 = tip - up * length * 0.25f;
                            AddPrimitive(branchGroup, "Twig", PrimitiveType.Cylinder, twigBase2 + Quaternion.Euler(0f, 0f, 70f) * Vector3.up * 0.25f,
                                new Vector3(obstacle.width * 0.45f, 0.26f, obstacle.width * 0.45f), branch).transform.rotation = Quaternion.Euler(0f, 0f, 70f);
                            AddPrimitive(branchGroup, "Weed", PrimitiveType.Cube, twigBase + new Vector3(0.1f, -0.15f, -0.05f),
                                new Vector3(0.05f, 0.5f, 0.03f), EnsureMaterial("Waterweed", new Color(0.26f, 0.38f, 0.20f)))
                                .transform.rotation = Quaternion.Euler(0f, 0f, -10f);
                            MovePivot(branchGroup, tip);
                            break;
                    }
            
                }
                group.SetActive(false);
                layouts[setup] = new LayoutVisuals { root = group, driftwood = driftwood.ToArray() };
            }

            var lineObject = new GameObject("AimLine");
            lineObject.transform.SetParent(root.transform, false);
            var aimLine = lineObject.AddComponent<LineRenderer>();
            aimLine.positionCount = 2;
            aimLine.startWidth = aimLine.endWidth = 0.04f;
            aimLine.sharedMaterial = EnsureUnlitMaterial("AimLine", Cream);
            aimLine.textureMode = LineTextureMode.Tile;
            aimLine.enabled = false;

            // Level and side-on: Someone and the player at the left, then about 16 units of river to the right,
            // from above their heads down to the bed.
            CinemachineCamera shot = AddFixedCamera("CM Throw", new Vector3(throwX + 7f, stageY + 1f, -15f), new Vector3(2f, 0f, 0f), 40f);
            // Cut to the throw camera behind the fade; the default two-second blend would swoop after it.
            UnityEngine.Object.FindAnyObjectByType<CinemachineBrain>().CustomBlends = EnsureCameraBlends();

            var minigame = root.AddComponent<StoneSkippingMinigame>();
            Set(minigame, "actions", input);
            Set(minigame, "player", rig.Player.Movement);
            Set(minigame, "throwSpot", throwSpot);
            Set(minigame, "demoSpot", demoSpot);
            Set(minigame, "flight", flight);
            Set(minigame, "fader", rig.Canvas.transform.Find("ScreenFader").GetComponent<ScreenFader>());
            Set(minigame, "throwCamera", shot);
            SetLayouts(minigame, layouts);
            Set(minigame, "aimLine", aimLine);
            Set(minigame, "stage", stage);
            stage.SetActive(false);
            return minigame;
        }

        static void SetLayouts(StoneSkippingMinigame minigame, LayoutVisuals[] layouts)
        {
            var serialized = new SerializedObject(minigame);
            SerializedProperty list = serialized.FindProperty("layouts");
            list.arraySize = layouts.Length;
            for (int i = 0; i < layouts.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("root").objectReferenceValue = layouts[i].root;
                SerializedProperty wood = element.FindPropertyRelative("driftwood");
                wood.arraySize = layouts[i].driftwood.Length;
                for (int j = 0; j < layouts[i].driftwood.Length; j++)
                    wood.GetArrayElementAtIndex(j).objectReferenceValue = layouts[i].driftwood[j];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static CinemachineBlenderSettings EnsureCameraBlends()
        {
            string path = $"{Root}/Data/CameraBlends.asset";
            var blends = AssetDatabase.LoadAssetAtPath<CinemachineBlenderSettings>(path);
            if (blends != null)
                return blends;

            blends = ScriptableObject.CreateInstance<CinemachineBlenderSettings>();
            blends.CustomBlends = new[]
            {
                new CinemachineBlenderSettings.CustomBlend
                {
                    From = "**ANY CAMERA**",
                    To = "CM Throw",
                    Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                }
            };
            AssetDatabase.CreateAsset(blends, path);
            return blends;
        }

        /// <summary>Counter top left, aim panel bottom centre, result in the middle, in the leaf HUD's style.</summary>
        internal static void BuildStoneHud(Transform canvas, StoneSkippingMinigame minigame)
        {
            var root = new GameObject("StoneSkippingHud", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            Vector2 centre = new Vector2(0.5f, 0.5f);
            RectTransform counterBox = AddPanel(root.transform, "CounterBox", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -36f), new Vector2(560f, 76f), PanelColor);
            TMP_Text counter = AddText(counterBox, "Counter", 40f, TextAlignmentOptions.Center, centre, centre, Vector2.zero, new Vector2(540f, 60f), Cream);
            TMP_Text result = AddText(root.transform, "Result", 72f, TextAlignmentOptions.Center,
                centre, centre, new Vector2(0f, 120f), new Vector2(1000f, 120f), Cream);

            RectTransform aimPanel = AddPanel(root.transform, "AimPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(560f, 200f), PanelColor);
            Sprite white = EnsureSprite("UI/White", 8, 8, 8f, (u, v) => Color.white);
            Sprite disc = EnsureSprite("UI/Disc", 128, 128, 128f, (u, v) => InCircle(u * 128f, v * 128f, 64f, 64f, 63f) ? Color.white : Color.clear);

            // Power bar on the left.
            var powerBack = AddImage(aimPanel, "PowerBack", white, new Color(1f, 1f, 1f, 0.15f), new Vector2(30f, 30f), new Vector2(300f, 36f));
            Image powerFill = AddImage(aimPanel, "PowerFill", white, new Color(0.95f, 0.70f, 0.35f), new Vector2(30f, 30f), new Vector2(300f, 36f));
            powerFill.type = Image.Type.Filled;
            powerFill.fillMethod = Image.FillMethod.Horizontal;
            powerFill.fillAmount = 0f;
            TMP_Text powerLabel = AddText(aimPanel, "PowerLabel", 28f, TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, new Vector2(30f, 76f), new Vector2(300f, 40f), Cream);
            powerLabel.text = "Hold E";

            // Angle gauge on the right: a quarter disc from 0° to 90° with its corner at the gauge origin.
            Vector2 origin = new Vector2(380f, 30f);
            AddWedge(aimPanel, "GaugeBack", disc, new Color(1f, 1f, 1f, 0.15f), origin, 90f);
            AddWedge(aimPanel, "BestBand", disc, new Color(0.55f, 0.80f, 0.55f, 0.8f), origin, 25f);
            AddWedge(aimPanel, "BandCut", disc, PanelColor, origin, 5f);
            Image needle = AddImage(aimPanel, "Needle", white, Cream, origin, new Vector2(150f, 6f));
            needle.rectTransform.pivot = new Vector2(0f, 0.5f);
            needle.rectTransform.anchoredPosition = origin;

            // On paper: the gauge and bars in pencil, the cut-out band in the paper's own colour.
            HudStyle.Paperize(root.transform);
            powerBack.color = new Color(MenuArt.InkColour.r, MenuArt.InkColour.g, MenuArt.InkColour.b, 0.12f);
            aimPanel.Find("GaugeBack").GetComponent<Image>().color = new Color(MenuArt.InkColour.r, MenuArt.InkColour.g, MenuArt.InkColour.b, 0.12f);
            aimPanel.Find("BandCut").GetComponent<Image>().color = MenuArt.Paper;
            needle.color = MenuArt.RedInk;

            var hud = canvas.gameObject.AddComponent<StoneSkippingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            Set(hud, "counter", counter);
            Set(hud, "result", result);
            Set(hud, "aimPanel", aimPanel.gameObject);
            Set(hud, "powerFill", powerFill);
            Set(hud, "needle", needle.rectTransform);
        }

        internal static Image AddImage(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            var rect = (RectTransform)imageObject.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = imageObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A pie slice of a disc from 0° (pointing right) up to the given angle, its centre at origin.</summary>
        static void AddWedge(Transform parent, string name, Sprite disc, Color color, Vector2 origin, float degrees)
        {
            const float radius = 150f;
            Image wedge = AddImage(parent, name, disc, color, origin - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f));
            wedge.type = Image.Type.Filled;
            wedge.fillMethod = Image.FillMethod.Radial360;
            wedge.fillOrigin = (int)Image.Origin360.Right;
            wedge.fillClockwise = false;
            wedge.fillAmount = degrees / 360f;
        }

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
            CharacterKit.Rig deer = CharacterKit.BuildDeer(companion.transform);
            // Facing left, towards whoever comes up the path.
            deer.Root.localScale = new Vector3(-1f, 1f, 1f);
            Interactable talk = AddInteractable(companion, "Talk", node, 1f, 2.3f);
            AddSpeaker(companion, talk, deer, "Someone");
            return talk;
        }

        /// <summary>
        /// Makes a character turn to the narrator and talk while its conversation runs, and lets the dialogue direct
        /// it by name (<<act Someone nod>>).
        /// </summary>
        internal static void AddSpeaker(GameObject holder, Interactable interactable, CharacterKit.Rig rig, string actorName)
        {
            var actor = holder.AddComponent<Actor>();
            Set(actor, "actorName", actorName);
            Set(actor, "animator", rig.Animator);
            Set(actor, "rig", rig.Root);
            var speaker = holder.AddComponent<Speaker>();
            Set(speaker, "interactable", interactable);
            Set(speaker, "animator", rig.Animator);
            Set(speaker, "rig", rig.Root);
        }

        /// <summary>
        /// The maple, its trunk foot at the given position: a painted trunk with a root flare and forking limbs, a
        /// side limb either way, and painted clumps of red and orange, the darker ones behind.
        /// </summary>
        internal static void AddMaple(Transform parent, Vector3 localPosition)
        {
            var tree = new GameObject("MapleTree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPosition;
            Color bark = new Color(0.50f, 0.36f, 0.27f);
            Material leavesA = EnsureMaterial("MapleRed", new Color(0.80f, 0.27f, 0.14f));
            Material leavesB = EnsureMaterial("MapleOrange", new Color(0.91f, 0.50f, 0.15f));
            PaintKit.AddTrunk(tree.transform, "Trunk", new Vector3(0f, -0.15f, 0f), 2.4f, 6.6f, bark);
            // Two limbs carry the side clumps, so a clump that falls (Chapter 5) leaves its limb behind.
            PaintKit.AddLimb(tree.transform, "BranchLeft", new Vector3(-0.1f, 4.1f, 0.05f), 3.8f, 1.4f, true, bark);
            PaintKit.AddLimb(tree.transform, "BranchRight", new Vector3(0.1f, 4.3f, 0.06f), 3.6f, 1.3f, false, bark);
            // Painted clumps, back to front: the darker ones behind, the brighter ones in front.
            Color red = PaintKit.BaseColour(leavesA), orange = PaintKit.BaseColour(leavesB);
            PaintKit.AddCanopy(tree.transform, "Canopy5", new Vector3(1.4f, 7.4f, 0.6f), 4.2f, 3.4f, orange * 0.8f, 4);
            PaintKit.AddCanopy(tree.transform, "Canopy4", new Vector3(-0.8f, 7.3f, 0.4f), 4.8f, 3.8f, red * 0.82f, 3);
            PaintKit.AddCanopy(tree.transform, "Canopy2", new Vector3(-2.7f, 5.5f, -0.4f), 4.8f, 3.8f, orange, 2);
            PaintKit.AddCanopy(tree.transform, "Canopy3", new Vector3(2.6f, 5.7f, -0.45f), 4.6f, 3.8f, Color.Lerp(orange, red, 0.3f), 0);
            PaintKit.AddCanopy(tree.transform, "Canopy1", new Vector3(0f, 6.4f, -0.5f), 6.8f, 4.9f, red, 1);
            PaintKit.AddCanopy(tree.transform, "Canopy6", new Vector3(-0.9f, 5.0f, -0.55f), 2.8f, 2.0f, Color.Lerp(red, orange, 0.5f), 5);
            // Leaves fallen round its foot.
            PaintKit.AddLeafPile(tree.transform, "FallenLeavesLeft", new Vector3(-1.6f, 0f, -0.3f), 2.2f, 0, Color.white);
            PaintKit.AddLeafPile(tree.transform, "FallenLeavesRight", new Vector3(1.5f, 0f, -0.2f), 1.6f, 1, Color.white);
        }

        /// <summary>Bench parts under an interactable spot, set back from the walking plane.</summary>
        internal static void AddBench(Transform parent)
        {
            // Cast-iron ends with armrests, slatted seat and back.
            PropKit.ParkBench(parent, new Vector3(0f, 0f, 1.2f), 2.2f);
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

        // ---------------------------------------------------------------- areas

        /// <summary>
        /// The player, cameras, chapter state, HUD, dialogue, area manager and chapter transition for a chapter
        /// made of areas. The areas must exist already. These objects sit outside every area so they keep running.
        /// </summary>
        internal static ChapterRig BuildChapterRig(InputActionAsset input, string chapterId, Vector3 playerPosition,
            Area[] areas, Area startArea, string nextScene, string cardText)
        {
            PlayerRig player = BuildPlayer(input, playerPosition);
            CinemachineCamera follow = BuildCamera(player.CameraTarget);

            var systems = new GameObject("Chapter");
            var chapter = systems.AddComponent<ChapterState>();
            Set(chapter, "chapterId", chapterId);
            var controller = systems.AddComponent<MinigameController>();
            Set(controller, "chapter", chapter);

            Canvas canvas = BuildCanvas();
            InteractPrompt prompt = BuildPrompt(canvas.transform);
            DialogueBridge bridge = BuildDialogue(player.Movement, controller, chapter);
            Interactor interactor = AddInteractor(player.Root, input, bridge, prompt);

            var manager = systems.AddComponent<AreaManager>();
            SetArray(manager, "areas", areas);
            Set(manager, "startArea", startArea);
            Set(manager, "player", player.Movement);
            Set(manager, "interactor", interactor);
            MenuKit.BuildPauseMenu(canvas.transform, player.Movement);
            ScreenFader fader = BuildFader(canvas.transform, true);
            Set(manager, "fader", fader);
            Set(manager, "cameraTarget", player.CameraTarget);
            // The camera stops at the ends of each area, so the screen edge is where the walk ends.
            Set(follow.gameObject.AddComponent<AreaCameraBounds>(), "manager", manager);

            var transition = systems.AddComponent<ChapterTransition>();
            Set(transition, "nextScene", nextScene);
            Set(transition, "cardText", cardText);
            Set(transition, "player", player.Movement);
            Set(transition, "interactor", interactor);
            Set(transition, "fader", fader);
            Set(transition, "actions", input);
            Set(bridge, "transition", transition);
            SetPieceCommands setPieces = BuildSetPieces(bridge);

            return new ChapterRig
            {
                Player = player, Follow = follow, Chapter = chapter, Controller = controller,
                Canvas = canvas, Bridge = bridge, Areas = manager, Transition = transition, SetPieces = setPieces
            };
        }

        /// <summary>
        /// The Yarn set-piece commands, with the memory tint: a warm vignette on its own canvas, drawn under the
        /// dialogue and HUD so lines stay readable while a memory plays.
        /// </summary>
        internal static SetPieceCommands BuildSetPieces(DialogueBridge bridge)
        {
            var canvasObject = new GameObject("Memory Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            Sprite vignette = EnsureSprite("UI/MemoryVignette", 320, 180, 100f, PaintMemoryVignette);
            Image tint = AddImage(canvasObject.transform, "Tint", vignette, Color.white, Vector2.zero, Vector2.zero);
            tint.raycastTarget = false;
            Stretch(tint.rectTransform);

            // The memory's picture, as a print with a cream border, above where the dialogue box sits.
            var centre = new Vector2(0.5f, 0.5f);
            Sprite white = EnsureSprite("UI/White", 8, 8, 8f, (u, v) => Color.white);
            RectTransform print = AddPanel(canvasObject.transform, "Print", centre, centre, new Vector2(0f, 150f), new Vector2(1000f, 586f),
                new Color(0.96f, 0.92f, 0.84f));
            print.GetComponent<Image>().sprite = white;
            ((RectTransform)AddImage(print, "Shadow", white, new Color(0f, 0f, 0f, 0.25f), new Vector2(14f, -16f), new Vector2(1000f, 586f)).transform)
                .SetAsFirstSibling();
            Image picture = AddImage(print, "Picture", null, Color.white, new Vector2(24f, 24f), new Vector2(952f, 538f));
            picture.preserveAspect = true;
            print.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            print.gameObject.SetActive(false);

            var commands = bridge.gameObject.AddComponent<SetPieceCommands>();
            Set(commands, "runner", bridge.Runner);
            Set(commands, "memoryTint", group);
            Set(commands, "memoryPicture", picture);
            SetArray(commands, "memoryPictures", MemoryKit.EnsureAll());
            return commands;
        }

        /// <summary>Sepia wash, light in the middle and deeper at the edges, like an old photograph.</summary>
        internal static Color PaintMemoryVignette(float u, float v)
        {
            float dx = (u - 0.5f) * 1.6f, dy = (v - 0.5f) * 1.2f;
            float edge = Ramp(0.35f, 0.95f, Mathf.Sqrt(dx * dx + dy * dy));
            float grain = (Noise(u, v, 160, 90, 7) - 0.5f) * 0.05f;
            float dim = 1f - edge * 0.6f;
            return new Color((0.55f + grain) * dim, (0.38f + grain) * dim, (0.22f + grain) * dim, 0.22f + edge * 0.55f);
        }

        /// <summary>A black image over the whole screen with a card line in the middle, invisible until a fade.</summary>
        internal static ScreenFader BuildFader(Transform canvas, bool startBlack)
        {
            var faderObject = new GameObject("ScreenFader", typeof(RectTransform), typeof(CanvasGroup));
            faderObject.transform.SetParent(canvas, false);
            var rect = (RectTransform)faderObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var image = faderObject.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            faderObject.GetComponent<CanvasGroup>().alpha = startBlack ? 1f : 0f;

            Vector2 centre = new Vector2(0.5f, 0.5f);
            TMP_Text card = AddText(faderObject.transform, "Card", 56f, TextAlignmentOptions.Center,
                centre, centre, Vector2.zero, new Vector2(1400f, 200f), Cream);
            card.gameObject.SetActive(false);

            var fader = faderObject.AddComponent<ScreenFader>();
            Set(fader, "startBlack", startBlack);
            Set(fader, "card", card);
            return fader;
        }

        /// <summary>An empty area root. minX and maxX are relative to originX.</summary>
        internal static Area AddArea(Transform parent, string name, string displayName, float originX, float minX, float maxX)
        {
            var areaObject = new GameObject(name);
            areaObject.transform.SetParent(parent, false);
            areaObject.transform.localPosition = new Vector3(originX, 0f, 0f);
            var area = areaObject.AddComponent<Area>();
            Set(area, "displayName", displayName);
            Set(area, "minX", originX + minX);
            Set(area, "maxX", originX + maxX);
            return area;
        }

        /// <summary>An interactable on the walking plane of an area, at a position relative to the area.</summary>
        internal static GameObject AddSpot(Transform area, string name, float localX, float y, string prompt, string node, float radius, float promptHeight)
        {
            var spot = new GameObject(name);
            spot.transform.SetParent(area, false);
            spot.transform.localPosition = new Vector3(localX, y, 0f);
            AddInteractable(spot, prompt, node, radius, promptHeight);
            return spot;
        }

        /// <summary>A way out of one area into another. Positions are relative to their areas.</summary>
        internal static void AddExit(AreaManager manager, Area from, float localX, float y, string prompt, Area target, float targetLocalX)
        {
            GameObject spot = AddSpot(from.transform, "ExitTo" + target.name, localX, y, prompt, string.Empty, 1f, 2.1f);
            var exit = spot.AddComponent<AreaExit>();
            Set(exit, "manager", manager);
            Set(exit, "target", target);
            Set(exit, "arrivalX", target.transform.position.x + targetLocalX);
        }

        // ---------------------------------------------------------------- bedroom

        /// <summary>Where the bedroom door stands, relative to the bedroom.</summary>
        internal const float BedroomDoorX = 5.2f;
        /// <summary>Where the player appears on coming home, relative to the bedroom: just inside the door.</summary>
        internal const float BedroomArrivalX = 4f;

        /// <summary>Keepsakes that join the bedroom as the story goes on. The photo, drawing and ticket are always there.</summary>
        internal enum Keepsake { Leaf, Stone, Map }

        /// <summary>
        /// The player's bedroom as an area: bed, window, keepsakes, desk lamp and door. Yarn nodes are named from the
        /// chapter prefix (Ch1_Bed, Ch1_Window, ...). The door is scenery; the chapter adds the exits once its
        /// AreaManager exists, using BedroomDoorX and BedroomArrivalX.
        /// </summary>
        internal static Area AddBedroom(Transform parent, float originX, string prefix, Color night, params Keepsake[] keepsakes)
        {
            const float wallZ = 3.3f;
            bool hasMap = Array.IndexOf(keepsakes, Keepsake.Map) >= 0;
            // The map hangs left of the bed, so the room reaches a little further that way when it is there.
            Area room = AddArea(parent, "Bedroom", "Home", originX, hasMap ? -7.4f : -6f, 6f);
            Transform area = room.transform;

            Material floor = EnsureMaterial("FloorWood", new Color(0.52f, 0.38f, 0.27f));
            Material wall = EnsureMaterial("BedroomWall", new Color(0.80f, 0.72f, 0.60f));
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            Material linen = EnsureMaterial("Linen", new Color(0.86f, 0.82f, 0.74f));
            Material blanket = EnsureMaterial("Blanket", new Color(0.55f, 0.30f, 0.24f));
            Material paper = EnsureMaterial("Paper", new Color(0.93f, 0.90f, 0.82f));
            Material red = EnsureMaterial("MapleRed", new Color(0.80f, 0.27f, 0.14f));
            Material orange = EnsureMaterial("MapleOrange", new Color(0.91f, 0.50f, 0.15f));

            // The floor runs on under the end walls, so no edge of it is ever seen.
            AddGround(area, "Bedroom_Floor", -18f, 18f, wallZ, _ => 0f, floor, EnsureMaterial("FloorSection", new Color(0.30f, 0.21f, 0.16f)));

            var shell = new GameObject("Room");
            shell.transform.SetParent(area, false);
            AddPrimitive(shell.transform, "BackWall", PrimitiveType.Cube, new Vector3(0f, 4f, wallZ + 0.1f), new Vector3(40f, 8f, 0.2f), wall);
            AddPrimitive(shell.transform, "Shelf", PrimitiveType.Cube, new Vector3(3.5f, 1.6f, wallZ - 0.2f), new Vector3(1.6f, 0.08f, 0.4f), wood);
            // The door stands proud of the wainscot, so the panelling never covers it.
            AddPrimitive(shell.transform, "Door", PrimitiveType.Cube, new Vector3(BedroomDoorX, 1.1f, wallZ - 0.12f), new Vector3(1.1f, 2.2f, 0.06f), wood);
            AddPrimitive(shell.transform, "DoorKnob", PrimitiveType.Sphere, new Vector3(BedroomDoorX - 0.4f, 1.05f, wallZ - 0.18f), new Vector3(0.08f, 0.08f, 0.08f),
                EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f)));
            // Desk, lamp (the room's own light, at its bulb), window, bed covers and everything else.
            InteriorKit.FurnishBedroom(shell.transform, wallZ, night, prefix);
            // The room ends in walls a little past where the player can walk.
            InteriorKit.AddEndWalls(shell.transform, (hasMap ? -7.4f : -6f) - 2.4f, 8.2f, wallZ, wall);
            // A little light from the night outside, so the far end of the room is not black.
            var nightLight = new GameObject("NightLight").AddComponent<Light>();
            nightLight.transform.SetParent(shell.transform, false);
            nightLight.transform.localPosition = new Vector3(-2f, 2.4f, 1.6f);
            nightLight.type = LightType.Point;
            nightLight.color = Color.Lerp(night, new Color(0.6f, 0.65f, 0.9f), 0.5f);
            nightLight.range = 8f;
            nightLight.intensity = 1.6f;

            // Spots, left to right. Spacing keeps every reach (radius) clear of its neighbours'.
            GameObject bed = AddSpot(area, "Bed", -4.9f, 0f, "Sleep", prefix + "_Bed", 0.8f, 1.6f);
            AddPrimitive(bed.transform, "Frame", PrimitiveType.Cube, new Vector3(0f, 0.25f, 1.6f), new Vector3(2.6f, 0.45f, 1.3f), wood);
            AddPrimitive(bed.transform, "Mattress", PrimitiveType.Cube, new Vector3(0f, 0.55f, 1.6f), new Vector3(2.5f, 0.2f, 1.2f), linen);
            AddPrimitive(bed.transform, "Pillow", PrimitiveType.Cube, new Vector3(-0.95f, 0.76f, 1.85f), new Vector3(0.5f, 0.16f, 0.5f), linen);
            AddPrimitive(bed.transform, "Pillow", PrimitiveType.Cube, new Vector3(-0.95f, 0.76f, 1.3f), new Vector3(0.5f, 0.16f, 0.5f), linen);

            GameObject photo = AddSpot(area, "Photo", -3.5f, 0f, "Look", prefix + "_Photo", 0.6f, 2.8f);
            AddPrimitive(photo.transform, "Frame", PrimitiveType.Cube, new Vector3(0f, 2.2f, wallZ - 0.02f), new Vector3(0.7f, 0.55f, 0.04f), wood);
            AddPrimitive(photo.transform, "Picture", PrimitiveType.Cube, new Vector3(0f, 2.2f, wallZ - 0.05f), new Vector3(0.6f, 0.45f, 0.03f),
                EnsureMaterial("PhotoSepia", new Color(0.72f, 0.60f, 0.44f)));

            GameObject window = AddSpot(area, "Window", -2f, 0f, "Look outside", prefix + "_Window", 0.8f, 2.9f);
            AddPrimitive(window.transform, "Frame", PrimitiveType.Cube, new Vector3(0f, 2.4f, wallZ - 0.03f), new Vector3(2.3f, 1.9f, 0.06f), wood);
            // The view itself is painted, by InteriorKit.
            AddPrimitive(window.transform, "BarUpright", PrimitiveType.Cube, new Vector3(0f, 2.4f, wallZ - 0.1f), new Vector3(0.06f, 1.6f, 0.03f), wood);
            AddPrimitive(window.transform, "BarAcross", PrimitiveType.Cube, new Vector3(0f, 2.4f, wallZ - 0.1f), new Vector3(2f, 0.06f, 0.03f), wood);
            AddPrimitive(window.transform, "Sill", PrimitiveType.Cube, new Vector3(0f, 1.45f, wallZ - 0.2f), new Vector3(2.5f, 0.08f, 0.4f), wood);

            if (Array.IndexOf(keepsakes, Keepsake.Stone) >= 0)
            {
                GameObject stone = AddSpot(area, "Stone", -0.6f, 0f, "Look", prefix + "_Stone", 0.5f, 2f);
                // On the right end of the window sill.
                AddPrimitive(stone.transform, "SkippingStone", PrimitiveType.Sphere, new Vector3(-0.35f, 1.52f, wallZ - 0.2f), new Vector3(0.28f, 0.07f, 0.2f),
                    EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f)));
            }

            GameObject ticket = AddSpot(area, "Ticket", 1f, 0f, "Look", prefix + "_Ticket", 0.5f, 1.4f);
            AddPrimitive(ticket.transform, "Stub", PrimitiveType.Cube, new Vector3(0f, 0.8f, 1.3f), new Vector3(0.3f, 0.01f, 0.14f), paper);

            GameObject drawing = AddSpot(area, "Drawing", 2.2f, 0f, "Look", prefix + "_Drawing", 0.6f, 2.8f);
            AddPrimitive(drawing.transform, "Sheet", PrimitiveType.Cube, new Vector3(0f, 2.1f, wallZ - 0.02f), new Vector3(0.8f, 0.6f, 0.02f), paper);
            // A child's maple: a red blob on a stick.
            AddPrimitive(drawing.transform, "Crown", PrimitiveType.Sphere, new Vector3(0f, 2.2f, wallZ - 0.04f), new Vector3(0.35f, 0.3f, 0.01f), red);
            AddPrimitive(drawing.transform, "Trunk", PrimitiveType.Cube, new Vector3(0f, 1.95f, wallZ - 0.04f), new Vector3(0.05f, 0.22f, 0.01f), wood);

            if (Array.IndexOf(keepsakes, Keepsake.Leaf) >= 0)
            {
                GameObject leaf = AddSpot(area, "Leaf", 3.4f, 0f, "Look", prefix + "_Leaf", 0.6f, 2.4f);
                // A book on the shelf with the pressed leaf showing at its edge.
                AddPrimitive(leaf.transform, "Book", PrimitiveType.Cube, new Vector3(0.1f, 1.7f, wallZ - 0.2f), new Vector3(0.5f, 0.12f, 0.35f),
                    EnsureMaterial("BookCover", new Color(0.36f, 0.30f, 0.42f)));
                AddPrimitive(leaf.transform, "PressedLeaf", PrimitiveType.Sphere, new Vector3(0.3f, 1.7f, wallZ - 0.38f), new Vector3(0.2f, 0.02f, 0.15f), orange);
            }

            if (hasMap)
            {
                GameObject map = AddSpot(area, "Map", -6.7f, 0f, "Look", prefix + "_Map", 0.5f, 2.8f);
                // The children's map, pinned to the wall: a pale sheet with a pencil route and a red tree.
                AddPrimitive(map.transform, "Sheet", PrimitiveType.Cube, new Vector3(0f, 2.2f, wallZ - 0.02f), new Vector3(0.9f, 0.65f, 0.02f), paper);
                AddPrimitive(map.transform, "Route", PrimitiveType.Cube, new Vector3(-0.05f, 2.12f, wallZ - 0.04f), new Vector3(0.6f, 0.02f, 0.01f),
                    EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f)));
                AddPrimitive(map.transform, "Tree", PrimitiveType.Sphere, new Vector3(0.28f, 2.3f, wallZ - 0.04f), new Vector3(0.22f, 0.2f, 0.01f), red);
            }

            return room;
        }

        /// <summary>
        /// Gives a ground strip (four vertices per column: top near, top far, face top, face bottom) each vertex's depth
        /// below the surface plus one in uv2, so the Leaving/World shader can hang a turf lip over the face's top edge
        /// and fade it into shadow with depth. The top keeps zero (no section). Done in place, once, on older meshes.
        /// </summary>
        internal static void AddSectionDepth(Mesh mesh)
        {
            if (mesh.uv2 != null && mesh.uv2.Length == mesh.vertexCount)
                return;
            Vector3[] vertices = mesh.vertices;
            var depth = new Vector2[vertices.Length];
            for (int i = 0; i + 3 < vertices.Length; i += 4)
            {
                depth[i + 2] = new Vector2(1f, 0f);
                depth[i + 3] = new Vector2(vertices[i + 2].y - vertices[i + 3].y + 1f, 0f);
            }
            mesh.uv2 = depth;
            EditorUtility.SetDirty(mesh);
        }

        /// <summary>
        /// Ground for an area: a strip following a height profile, with a face along its near edge
        /// so it reads as a solid band. The mesh is kept once created; delete the asset to change its shape.
        /// </summary>
        internal static void AddGround(Transform area, string meshName, float minX, float maxX, float farZ, Func<float, float> height, Material top, Material face)
        {
            string path = $"{Root}/Art/Environments/{meshName}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                const float step = 1f, nearZ = -1.5f, bottomY = -14f, uvScale = 0.2f;
                int columns = Mathf.RoundToInt((maxX - minX) / step) + 1;
                var vertices = new Vector3[columns * 4];
                var uvs = new Vector2[columns * 4];
                var topTriangles = new int[(columns - 1) * 6];
                var faceTriangles = new int[(columns - 1) * 6];
                for (int i = 0; i < columns; i++)
                {
                    float x = minX + i * step;
                    float y = height(x);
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
                    topTriangles[t] = a; topTriangles[t + 1] = b; topTriangles[t + 2] = c;
                    topTriangles[t + 3] = c; topTriangles[t + 4] = b; topTriangles[t + 5] = d;

                    int e = a + 2, f = a + 3, g = a + 6, h = a + 7;
                    faceTriangles[t] = f; faceTriangles[t + 1] = e; faceTriangles[t + 2] = g;
                    faceTriangles[t + 3] = f; faceTriangles[t + 4] = g; faceTriangles[t + 5] = h;
                }

                mesh = new Mesh { name = meshName, vertices = vertices, uv = uvs, subMeshCount = 2 };
                mesh.SetTriangles(topTriangles, 0);
                mesh.SetTriangles(faceTriangles, 1);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            AddSectionDepth(mesh);

            var ground = new GameObject("Ground");
            ground.transform.SetParent(area, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterials = new[] { top, face };
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
            ground.isStatic = true;
        }

        // ---------------------------------------------------------------- scenery

        /// <summary>A round tree, the kind that fills a background, with its trunk showing below the leaves.</summary>
        internal static void AddTree(Transform parent, Vector3 localPosition, float width, float height, Material foliage) =>
            AddTree(parent, "Tree", localPosition, width, height, PaintKit.BaseColour(foliage), TreeBark);

        /// <summary>
        /// A round tree in a given leaf and bark colour (distant ones tint both toward the haze). Every painted
        /// background tree goes through here: the canopy's leaves start about a quarter of the way up its shape, so
        /// without a trunk it floats over the ground. The trunk stands just behind the canopy and reaches up into it.
        /// </summary>
        internal static void AddTree(Transform parent, string name, Vector3 localPosition, float width, float height, Color leaves, Color bark)
        {
            PaintKit.AddTrunk(parent, name + "Trunk", localPosition + new Vector3(0f, -0.1f, 0.05f), width * 0.34f, height * 0.6f, bark);
            // Which of the canopy shapes it uses follows from where it stands.
            int variant = Mathf.Abs(Mathf.RoundToInt(localPosition.x * 3.1f + localPosition.z * 1.7f));
            PaintKit.AddCanopy(parent, name, localPosition + Vector3.up * height * 0.5f, width * 1.15f, height, leaves, variant);
        }

        internal static readonly Color TreeBark = new Color(0.44f, 0.33f, 0.26f);

        /// <summary>Trees scattered over a rectangle on the ground (x and z relative to the parent). Same seed, same trees.</summary>
        internal static void ScatterTrees(Transform parent, int seed, int count, Rect xz, Func<float, float> groundY, Material[] foliage)
        {
            var random = new System.Random(seed);
            float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            // Buildings already standing here. A flat canopy whose plane passes through one is cut off by its walls.
            // Ground slabs (no taller than the ground the tree stands on) and the big distant hills don't count.
            var solids = new System.Collections.Generic.List<MeshRenderer>();
            foreach (MeshRenderer solid in parent.GetComponentsInChildren<MeshRenderer>())
            {
                Vector3 size = solid.bounds.size;
                if (size.y > 1.5f && size.y < 30f && size.z < 20f && solid.sharedMaterial != null && solid.sharedMaterial.renderQueue < 2500)
                    solids.Add(solid);
            }
            for (int i = 0; i < count; i++)
            {
                float x = Next(xz.xMin, xz.xMax), z = Next(xz.yMin, xz.yMax);
                float width = Next(4f, 7f), height = Next(6f, 10f);
                Material leaves = foliage[random.Next(foliage.Length)];
                Vector3 foot = new Vector3(x, groundY(x), z);
                // Step back behind any solid the canopy would slice through.
                for (int pass = 0; pass < 3; pass++)
                {
                    Vector3 world = parent.TransformPoint(foot);
                    float halfWidth = width * 1.15f * 0.5f * parent.lossyScale.x;
                    bool moved = false;
                    foreach (MeshRenderer solid in solids)
                    {
                        Bounds b = solid.bounds;
                        if (world.z > b.min.z - 0.1f && world.z < b.max.z + 0.1f
                            && world.x + halfWidth > b.min.x && world.x - halfWidth < b.max.x
                            && b.max.y > world.y + 1f && world.y + height > b.min.y)
                        {
                            foot.z += (b.max.z + 0.5f - world.z) / Mathf.Max(parent.lossyScale.z, 0.0001f);
                            moved = true;
                        }
                    }
                    if (!moved)
                        break;
                }
                AddTree(parent, foot, width, height, leaves);
            }
        }

        /// <summary>Mostly gold, with a few evergreens for contrast. The same mix as the Chapter 1 forest.</summary>
        internal static Material[] AutumnFoliage()
        {
            Material gold = EnsureMaterial("ForestGold", new Color(0.93f, 0.70f, 0.22f));
            Material orange = EnsureMaterial("ForestOrange", new Color(0.88f, 0.50f, 0.17f));
            Material amber = EnsureMaterial("ForestAmber", new Color(0.80f, 0.60f, 0.22f));
            Material rust = EnsureMaterial("ForestRust", new Color(0.70f, 0.32f, 0.15f));
            Material pine = EnsureMaterial("ForestPine", new Color(0.32f, 0.38f, 0.22f));
            return new[] { gold, gold, gold, orange, orange, amber, amber, rust, pine };
        }

        /// <summary>A line of far hills that closes off an area's horizon.</summary>
        internal static void AddDistantHills(Transform parent, Material far, Material near)
        {
            AddPrimitive(parent, "DistantHill1", PrimitiveType.Sphere, new Vector3(-300f, -10f, 480f), new Vector3(460f, 90f, 120f), far);
            AddPrimitive(parent, "DistantHill2", PrimitiveType.Sphere, new Vector3(120f, -10f, 500f), new Vector3(520f, 110f, 120f), far);
            AddPrimitive(parent, "DistantHill3", PrimitiveType.Sphere, new Vector3(-80f, -10f, 420f), new Vector3(320f, 56f, 100f), near);
            AddPrimitive(parent, "DistantHill4", PrimitiveType.Sphere, new Vector3(340f, -10f, 430f), new Vector3(340f, 64f, 100f), near);
        }

        /// <summary>A house of cubes with a pitched roof, its door and two windows facing the camera.</summary>
        internal static void AddHouse(Transform parent, string name, Vector3 localPosition, Vector3 size, Material wall, Material roof, Material windows)
        {
            var house = new GameObject(name);
            house.transform.SetParent(parent, false);
            house.transform.localPosition = localPosition;
            Material dark = EnsureMaterial("HouseDark", new Color(0.30f, 0.21f, 0.17f));
            float front = -size.z * 0.5f - 0.05f;
            PaintKit.Plank(wall);

            AddPrimitive(house.transform, "Walls", PrimitiveType.Cube, new Vector3(0f, size.y * 0.5f, 0f), size, wall);
            AddMesh(house.transform, "Roof", EnsureRoofMesh(), new Vector3(0f, size.y, 0f), new Vector3(size.x * 1.12f, size.y * 0.6f, size.z * 1.12f), roof);
            // A thick dark line along the eave and the ridge, the way a drawn house has one.
            float span = size.x * 1.14f, rise = size.y * 0.6f, thickness = Mathf.Max(0.12f, size.y * 0.035f);
            Material line = EnsureMaterial("Roofline", new Color(0.18f, 0.12f, 0.11f));
            AddPrimitive(house.transform, "Eave", PrimitiveType.Cube, new Vector3(0f, size.y, -size.z * 0.56f - 0.04f),
                new Vector3(span, thickness, thickness), line);
            AddPrimitive(house.transform, "Ridge", PrimitiveType.Cube, new Vector3(0f, size.y + rise, 0f),
                new Vector3(span, thickness, thickness), line);
            AddPrimitive(house.transform, "Door", PrimitiveType.Cube, new Vector3(0f, size.y * 0.25f, front), new Vector3(size.x * 0.13f, size.y * 0.5f, 0.1f), dark);
            AddPrimitive(house.transform, "WindowLeft", PrimitiveType.Cube, new Vector3(-size.x * 0.29f, size.y * 0.58f, front), new Vector3(size.x * 0.16f, size.y * 0.3f, 0.1f), windows);
            AddPrimitive(house.transform, "WindowRight", PrimitiveType.Cube, new Vector3(size.x * 0.29f, size.y * 0.58f, front), new Vector3(size.x * 0.16f, size.y * 0.3f, 0.1f), windows);
            // Window bars, so a lit window reads as panes rather than a block of colour.
            foreach (float x in new[] { -size.x * 0.29f, size.x * 0.29f })
            {
                AddPrimitive(house.transform, "WindowBar", PrimitiveType.Cube, new Vector3(x, size.y * 0.58f, front - 0.06f), new Vector3(size.x * 0.012f, size.y * 0.3f, 0.02f), dark);
                AddPrimitive(house.transform, "WindowBar", PrimitiveType.Cube, new Vector3(x, size.y * 0.58f, front - 0.06f), new Vector3(size.x * 0.16f, size.y * 0.012f, 0.02f), dark);
                AddPrimitive(house.transform, "Sill", PrimitiveType.Cube, new Vector3(x, size.y * 0.42f, front - 0.06f), new Vector3(size.x * 0.19f, size.y * 0.025f, 0.12f), dark);
            }
        }

        // ---------------------------------------------------------------- cameras

        /// <summary>A fixed wide shot that holds when the chapter opens.</summary>
        internal static void AddEstablishingShot(Vector3 position, Vector3 euler, PlayerMovement player)
        {
            CinemachineCamera shot = AddFixedCamera("CM Establishing", position, euler, 40f);
            var script = shot.gameObject.AddComponent<EstablishingShot>();
            Set(script, "shot", shot);
            Set(script, "player", player);
        }

        /// <summary>A fixed closer shot used while the player talks to one speaker.</summary>
        internal static void AddDialogueCamera(Vector3 position, Interactable speaker, DialogueBridge bridge, MinigameController minigames)
        {
            CinemachineCamera shot = AddFixedCamera("CM Dialogue", position, Vector3.zero, 34f);
            var script = shot.gameObject.AddComponent<DialogueCamera>();
            Set(script, "shot", shot);
            Set(script, "speaker", speaker);
            Set(script, "dialogue", bridge);
            Set(script, "minigames", minigames);
        }

        internal static CinemachineCamera AddFixedCamera(string name, Vector3 position, Vector3 euler, float fieldOfView)
        {
            var cameraObject = new GameObject(name);
            cameraObject.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
            var shot = cameraObject.AddComponent<CinemachineCamera>();
            LensSettings lens = shot.Lens;
            lens.FieldOfView = fieldOfView;
            lens.FarClipPlane = 2000f;
            shot.Lens = lens;
            // Below the follow camera until its script raises it.
            shot.Priority = -1;
            return shot;
        }

        // ---------------------------------------------------------------- build settings

        internal static void AddToBuildSettingsAfter(string scenePath, string afterPath)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            int index = scenes.FindIndex(s => s.path == afterPath);
            scenes.Insert(index < 0 ? scenes.Count : index + 1, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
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

            DialogueStyle.Apply(instance);

            // Asides: a second runner of its own, sharing the main runner's variables, so a line can be spoken
            // during a minigame without touching the conversation.
            var asideObject = new GameObject("Aside Runner");
            asideObject.transform.SetParent(instance.transform, false);
            asideObject.SetActive(false);
            var asideRunner = asideObject.AddComponent<DialogueRunner>();
            Set(asideRunner, "yarnProject", AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath));
            Set(asideRunner, "variableStorage", new SerializedObject(runner).FindProperty("variableStorage").objectReferenceValue);
            AsidePresenter asidePresenter = DialogueStyle.BuildAside(asideObject, instance.transform.Find("Canvas"));
            SetArray(asideRunner, "dialoguePresenters", new UnityEngine.Object[] { asidePresenter });
            var asideChannel = asideObject.AddComponent<AsideChannel>();
            Set(asideChannel, "runner", asideRunner);
            asideObject.SetActive(true);
            var talk = instance.AddComponent<MinigameTalk>();
            Set(talk, "controller", controller);
            Set(talk, "channel", asideChannel);

            var bridge = instance.AddComponent<DialogueBridge>();
            Set(bridge, "asides", asideChannel);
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

        /// <summary>
        /// A slip of notepaper above whatever can be used, in the same hand as the conversation box: an inked key, the
        /// action in handwriting, and a little tail pointing down at the thing. It grows and shrinks to fit its words.
        /// </summary>
        internal static InteractPrompt BuildPrompt(Transform canvas)
        {
            RectTransform box = AddPanel(canvas, "InteractPrompt", Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(200f, 64f), Color.white);
            var paper = box.GetComponent<Image>();
            paper.sprite = DialogueStyle.Paper();
            paper.type = Image.Type.Sliced;
            paper.pixelsPerUnitMultiplier = 2.4f;
            // A little crooked, like a note tucked in somewhere.
            box.localRotation = Quaternion.Euler(0f, 0f, 1.5f);

            // The layout sizes every child from its preferred size, so the slip always fits the words on one line.
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(30, 26, 14, 16);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // The tail: a small paper point under the slip, outside the layout.
            Image tail = AddImage(box, "Tail", PromptTail(), Color.white, Vector2.zero, new Vector2(28f, 16f));
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tail.rectTransform.pivot = new Vector2(0.5f, 1f);
            tail.rectTransform.anchoredPosition = new Vector2(0f, 9f);
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // The key: a blot of ink with the letter left in paper, like a stamp.
            RectTransform keyCap = AddPanel(box, "KeyCap", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f), Color.white);
            keyCap.GetComponent<Image>().sprite = PromptKey();
            var keySize = keyCap.gameObject.AddComponent<LayoutElement>();
            keySize.minWidth = keySize.minHeight = keySize.preferredWidth = keySize.preferredHeight = 40f;

            // The letter fills the key and centres itself, so it stays centred whatever the glyph's width.
            TMP_Text keyText = AddText(keyCap, "Key", 24f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, MenuArt.Paper);
            keyText.rectTransform.anchorMin = Vector2.zero;
            keyText.rectTransform.anchorMax = Vector2.one;
            keyText.rectTransform.offsetMin = keyText.rectTransform.offsetMax = Vector2.zero;
            keyText.textWrappingMode = TextWrappingModes.NoWrap;
            keyText.font = MenuArt.Serif();
            keyText.text = "E";
            TMP_Text text = AddText(box, "Action", 34f, TextAlignmentOptions.Left,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 44f), MenuArt.InkColour);
            text.font = MenuArt.Hand();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;

            var prompt = canvas.gameObject.AddComponent<InteractPrompt>();
            Set(prompt, "label", box);
            Set(prompt, "text", text);
            Set(prompt, "keyText", keyText);
            return prompt;
        }

        /// <summary>The prompt's tail: a small point of the same paper, with the paper's soft shadow on one side.</summary>
        static Sprite PromptTail() => EnsureSprite("UI/PromptTail", 56, 32, 2f, (u, v) =>
        {
            float half = v * 0.5f;
            if (Mathf.Abs(u - 0.5f) < half - 0.02f)
                return Shade(MenuArt.Paper, 0.97f);
            if (Mathf.Abs(u - 0.47f) < half + 0.02f)
                return new Color(0f, 0f, 0f, 0.22f);
            return Color.clear;
        });

        /// <summary>The key on the prompt: a rounded blot of ink with a slightly uneven edge.</summary>
        static Sprite PromptKey() => EnsureSprite("UI/PromptKey", 80, 80, 2f, (u, v) =>
        {
            float x = u * 80f, y = v * 80f;
            float wobble = (Noise(u, v, 12, 12, 5) - 0.5f) * 3f;
            if (!InBox(x, y, 4f + wobble, 76f - wobble, 4f - wobble, 76f + wobble, 14f))
                return Color.clear;
            return Shade(MenuArt.InkColour, 1f + (Noise(u, v, 40, 40, 6) - 0.5f) * 0.25f);
        });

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
            TMP_Text result = AddText(root.transform, "Result", 72f, TextAlignmentOptions.Center,
                centre, centre, new Vector2(0f, 120f), new Vector2(1000f, 120f), Cream);

            HudStyle.Paperize(root.transform);

            // The HUD script lives on the canvas so it stays enabled while its root is hidden.
            var hud = canvas.gameObject.AddComponent<LeafCatchingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            Set(hud, "counter", counter);
            Set(hud, "timer", timer);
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
            AddMouseActions();
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        /// <summary>Adds the mouse pointer and button that map-tracing draws with, to an asset made before they existed.</summary>
        static void AddMouseActions()
        {
            var asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
            InputActionMap map = asset.FindActionMap("Player", true);
            bool changed = false;
            if (map.FindAction("Point") == null)
            {
                InputAction point = map.AddAction("Point", InputActionType.Value);
                point.expectedControlType = "Vector2";
                point.AddBinding("<Mouse>/position");
                changed = true;
            }
            if (map.FindAction("Draw") == null)
            {
                map.AddAction("Draw", InputActionType.Button).AddBinding("<Mouse>/leftButton");
                changed = true;
            }
            if (changed)
            {
                File.WriteAllText(InputPath, asset.ToJson());
                AssetDatabase.ImportAsset(InputPath);
            }
            UnityEngine.Object.DestroyImmediate(asset);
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
            SurfaceKit.Apply(material, name);
            return material;
        }

        /// <summary>
        /// Painted, moving water (Leaving/Water): near colour, the sky's colour reflected toward the far shore, the far
        /// bank's trees reflected along the far edge, and the depths seen from the side. The colours are set on every
        /// build, so this code is the one place they live. Alpha below one makes a see-through front.
        /// </summary>
        internal static Material EnsureWaterMaterial(string name, Color near, Color far, Color reflect, Color deep,
            float alpha = 1f, float farStart = 10f, float farEnd = 80f, float reflectBand = 0.12f)
        {
            string path = $"{Root}/Art/Materials/Water_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Leaving/Water"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_Near", near);
            material.SetColor("_Far", far);
            material.SetColor("_Ripple", Color.Lerp(far, Color.white, 0.45f));
            material.SetColor("_Dark", Shade(near, 0.62f));
            material.SetColor("_Reflect", reflect);
            material.SetColor("_Deep", deep);
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_FarStart", farStart);
            material.SetFloat("_FarEnd", farEnd);
            material.SetFloat("_ReflectBand", reflectBand);
            material.SetFloat("_ZWrite", alpha < 1f ? 0f : 1f);
            material.renderQueue = alpha < 1f ? (int)RenderQueue.Transparent : (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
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

        /// <summary>An unlit material that lets what is behind it show through, by the colour's alpha.</summary>
        internal static Material EnsureTransparentMaterial(string name, Color color)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // A pitched roof one unit wide, deep and tall, with its ridge along X.
        internal static Mesh EnsureRoofMesh()
        {
            string path = $"{Root}/Art/Environments/Roof_Prism.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null && mesh.vertexCount == 18)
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
                frontRight, ridgeRight, backRight,
                // The underside, so the overhang seen from the street below is closed and not a hole into the sky.
                frontLeft, frontRight, backRight, backLeft
            };
            var triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 14, 16, 17 };

            // An older roof without its underside is rebuilt in place, so every scene that uses it keeps its reference.
            bool exists = mesh != null;
            if (!exists)
                mesh = new Mesh { name = "Roof_Prism" };
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (exists)
                EditorUtility.SetDirty(mesh);
            else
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

        internal static LeafCatchingConfig EnsureLeafConfig(string name, string talkPrefix, Action<LeafCatchingConfig> configure)
        {
            string path = $"{Root}/Data/Minigames/{name}.asset";
            var config = AssetDatabase.LoadAssetAtPath<LeafCatchingConfig>(path);
            if (config != null)
            {
                // Configs made before the talk layer have no prefix; fill it in without touching anything else.
                if (string.IsNullOrEmpty(config.talkPrefix) && !string.IsNullOrEmpty(talkPrefix))
                {
                    config.talkPrefix = talkPrefix;
                    EditorUtility.SetDirty(config);
                }
                return config;
            }

            config = ScriptableObject.CreateInstance<LeafCatchingConfig>();
            config.talkPrefix = talkPrefix;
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

        /// <summary>
        /// Soil seen in section: wavy layers of slightly different browns with darker seams between them, and stones
        /// lodged in it, each lit from above with a shadow under it. Tileable.
        /// </summary>
        internal static Color PaintEarth(float u, float v)
        {
            Color[] layers =
            {
                new Color(0.42f, 0.31f, 0.22f), new Color(0.36f, 0.26f, 0.19f), new Color(0.47f, 0.36f, 0.26f),
                new Color(0.33f, 0.24f, 0.18f), new Color(0.44f, 0.34f, 0.25f), new Color(0.38f, 0.29f, 0.22f)
            };
            float wave = (Noise(u, v, 4, 2, 21) - 0.5f) * 0.9f + (Noise(u, v, 16, 4, 22) - 0.5f) * 0.25f;
            float strata = v * 6f + wave;
            int layer = ((int)Mathf.Floor(strata) % 6 + 6) % 6;
            float within = strata - Mathf.Floor(strata);
            Color earth = layers[layer];
            // Seams between layers, and a little grain within each.
            if (within < 0.06f)
                earth = Shade(earth, 0.72f);
            earth = Shade(earth, 0.9f + 0.2f * Noise(u, v, 64, 24, 23));

            // Stones: one chance per cell, an ellipse lit from the upper left.
            const int cells = 13;
            float cx = u * cells, cy = v * cells;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int ix = Mathf.FloorToInt(cx) + dx, iy = Mathf.FloorToInt(cy) + dy;
                int wx = ((ix % cells) + cells) % cells, wy = ((iy % cells) + cells) % cells;
                if (Hash(wx, wy, cells, cells, 24) > 0.22f)
                    continue;
                float px = ix + 0.2f + 0.6f * Hash(wx, wy, cells, cells, 25);
                float py = iy + 0.2f + 0.6f * Hash(wx, wy, cells, cells, 26);
                // Mostly small grit, now and then a bigger stone.
                float size = Hash(wx, wy, cells, cells, 27);
                float rx = 0.08f + 0.34f * size * size * size, ry = rx * (0.55f + 0.3f * Hash(wx, wy, cells, cells, 28));
                float ex = (cx - px) / rx, ey = (cy - py) / ry;
                float r = ex * ex + ey * ey;
                if (r < 1f)
                {
                    Color stone = Color.Lerp(new Color(0.52f, 0.48f, 0.44f), new Color(0.66f, 0.58f, 0.48f), Hash(wx, wy, cells, cells, 29));
                    float light = Mathf.Clamp01(0.75f - ex * 0.25f + ey * 0.35f);
                    return Shade(stone, 0.7f + 0.45f * light);
                }
                // A soft shadow just under each stone.
                float sy = (cy - (py - ry * 0.35f)) / (ry * 1.1f);
                if (ex * ex + sy * sy < 1.15f)
                    earth = Shade(earth, 0.82f);
            }
            return earth;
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

        // Dusk panorama for Chapter 3: the last warmth at the horizon under a deepening blue.
        internal static Color PaintSkyDusk(float u, float v)
        {
            float elevation = (v - 0.5f) * 180f;
            Color sky = Color.Lerp(new Color(0.90f, 0.62f, 0.50f), new Color(0.56f, 0.44f, 0.60f), Ramp(0f, 10f, elevation));
            sky = Color.Lerp(sky, new Color(0.24f, 0.26f, 0.46f), Ramp(6f, 30f, elevation));
            sky = Color.Lerp(sky, new Color(0.09f, 0.11f, 0.26f), Ramp(24f, 70f, elevation));

            float cloud = 0.6f * Noise(u, v, 24, 60, 12) + 0.4f * Noise(u, v, 48, 120, 13);
            cloud = Ramp(0.54f, 0.74f, cloud);
            float band = Ramp(2f, 6f, elevation) * (1f - Ramp(18f, 32f, elevation));
            return Color.Lerp(sky, new Color(0.74f, 0.56f, 0.62f), cloud * band * 0.6f);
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
                case Vector2 flat: property.vector2Value = flat; break;
                case Color colour: property.colorValue = colour; break;
                case int whole: property.intValue = whole; break;
                case float[] numbers:
                    property.arraySize = numbers.Length;
                    for (int i = 0; i < numbers.Length; i++)
                        property.GetArrayElementAtIndex(i).floatValue = numbers[i];
                    break;
                default: throw new ArgumentException($"Unsupported value type for '{field}'.");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetArray(UnityEngine.Object target, string field, UnityEngine.Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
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
