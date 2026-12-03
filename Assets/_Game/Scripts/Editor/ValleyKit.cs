using System.Collections.Generic;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.StoneSkipping;
using Leaving.Minigames.TeaSteeping;
using Leaving.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Places shared by Chapters 4 and 5: Wren's kitchen, the station with its train, and the tea-steeping and
    /// late-autumn stone-skipping pieces that go with them.
    /// </summary>
    internal static class ValleyKit
    {
        internal const float KitchenWallZ = 3.3f;

        internal static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        internal static Material Wood() => EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
        internal static Material Glow() => EnsureUnlitMaterial("WindowGlow", new Color(1f, 0.84f, 0.45f));
        internal static Material DarkWindow() => EnsureMaterial("WindowDark", new Color(0.12f, 0.13f, 0.18f));
        internal static Material Porcelain() => EnsureMaterial("Porcelain", new Color(0.93f, 0.91f, 0.86f));

        /// <summary>What a chapter needs back from the kitchen: the parts that light up.</summary>
        internal sealed class KitchenParts
        {
            public readonly List<Renderer> Windows = new List<Renderer>();
            public readonly List<Light> Lamps = new List<Light>();
            public readonly List<GameObject> Glows = new List<GameObject>();
        }

        /// <summary>
        /// Wren's kitchen: a window on the hill with her chair, the fridge, a table with two chairs and two cups,
        /// the counter with the kettle, a shelf with the tea tin, a clock, the light switches and the door.
        /// Spots are added by each chapter, which has its own things to look at here.
        /// </summary>
        internal static KitchenParts BuildKitchen(Transform area, Color viewSky, bool lit, bool snow = false)
        {
            var parts = new KitchenParts();
            Material floor = EnsureMaterial("KitchenTiles", new Color(0.62f, 0.56f, 0.48f));
            Material wall = EnsureMaterial("KitchenWall", new Color(0.78f, 0.80f, 0.66f));
            Material cupboard = EnsureMaterial("KitchenCupboard", new Color(0.52f, 0.62f, 0.56f));
            Material worktop = EnsureMaterial("Worktop", new Color(0.70f, 0.64f, 0.54f));
            Material tablecloth = EnsureMaterial("Tablecloth", new Color(0.78f, 0.36f, 0.30f));
            Material tin = EnsureMaterial("TeaTin", new Color(0.24f, 0.36f, 0.30f));
            Material cushion = EnsureMaterial("Cushion", new Color(0.66f, 0.48f, 0.30f));
            Material fridge = EnsureMaterial("Fridge", new Color(0.86f, 0.84f, 0.78f));
            Material sepia = EnsureMaterial("PhotoSepia", new Color(0.72f, 0.60f, 0.44f));

            AddGround(area, "Kitchen_Floor", -18f, 18f, KitchenWallZ, _ => 0f, floor, EnsureMaterial("FloorSection", new Color(0.30f, 0.21f, 0.16f)));
            var room = new GameObject("Room");
            room.transform.SetParent(area, false);
            Transform r = room.transform;
            AddPrimitive(r, "BackWall", PrimitiveType.Cube, new Vector3(0f, 4f, KitchenWallZ + 0.1f), new Vector3(40f, 8f, 0.2f), wall);
            AddPrimitive(r, "Skirting", PrimitiveType.Cube, new Vector3(0f, 0.08f, KitchenWallZ - 0.02f), new Vector3(40f, 0.16f, 0.04f), Wood());

            // The window on the hill, with her chair pulled up to it.
            AddPrimitive(r, "WindowFrame", PrimitiveType.Cube, new Vector3(-6f, 2.4f, KitchenWallZ - 0.03f), new Vector3(2.5f, 2f, 0.06f), Wood());
            // The view of the hill: painted, like the bedroom's; no valley house in it, since this is the house.
            InteriorKit.AddWindowView(r, (snow ? "KitchenSnow_" : "Kitchen_") + ColorUtility.ToHtmlStringRGB(viewSky),
                new Vector3(-6f, 2.4f, KitchenWallZ - 0.08f), new Vector2(2.2f, 1.7f), viewSky, false, snow, false);
            AddPrimitive(r, "WindowBar", PrimitiveType.Cube, new Vector3(-6f, 2.4f, KitchenWallZ - 0.12f), new Vector3(0.06f, 1.7f, 0.03f), Wood());
            AddPrimitive(r, "Sill", PrimitiveType.Cube, new Vector3(-6f, 1.45f, KitchenWallZ - 0.2f), new Vector3(2.7f, 0.08f, 0.4f), Wood());
            AddChair(r, new Vector3(-6f, 0f, 2.2f), cushion);

            // Fridge, covered in photographs.
            FurnitureKit.Fridge(r, new Vector3(-3.6f, 0f, 2.7f), new Vector3(1.2f, 2.1f, 1f), fridge);
            var random = new System.Random(4);
            for (int i = 0; i < 7; i++)
            {
                float x = -3.6f + Mathf.Lerp(-0.42f, 0.42f, (float)random.NextDouble());
                float y = Mathf.Lerp(1.1f, 2f, (float)random.NextDouble());
                // A snapshot: white border, the picture, a magnet holding it on.
                AddPrimitive(r, "Photo", PrimitiveType.Cube, new Vector3(x, y, 2.18f), new Vector3(0.26f, 0.2f, 0.01f), EnsureMaterial("PhotoBorder", new Color(0.94f, 0.92f, 0.86f)));
                AddPrimitive(r, "PhotoPicture", PrimitiveType.Cube, new Vector3(x, y + 0.01f, 2.172f), new Vector3(0.21f, 0.14f, 0.005f), i == 3 ? sepia
                    : EnsureMaterial("PhotoPicture" + i % 4, PhotoColours[i % 4]));
                AddPrimitive(r, "Magnet", PrimitiveType.Sphere, new Vector3(x, y + 0.09f, 2.16f), new Vector3(0.05f, 0.05f, 0.03f),
                    EnsureMaterial("Magnet" + i % 3, MagnetColours[i % 3]));
            }

            // Table, cloth, two chairs and two cups.
            FurnitureKit.Table(r, new Vector3(0f, 0f, 1.7f), new Vector3(2.4f, 0.84f, 1.2f), Wood());
            AddPrimitive(r, "Cloth", PrimitiveType.Cube, new Vector3(0f, 0.85f, 1.7f), new Vector3(1.6f, 0.02f, 1.24f), tablecloth);
            // The cloth hangs a little over the near edge.
            AddPrimitive(r, "ClothDrop", PrimitiveType.Cube, new Vector3(0f, 0.77f, 1.07f), new Vector3(1.6f, 0.16f, 0.02f), tablecloth);
            AddChair(r, new Vector3(-1.7f, 0f, 1.9f), cushion);
            AddChair(r, new Vector3(1.7f, 0f, 1.9f), cushion);
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                AddPrimitive(r, "Cup", PrimitiveType.Cylinder, new Vector3(x, 0.94f, 1.5f), new Vector3(0.16f, 0.07f, 0.16f), Porcelain());
                AddPrimitive(r, "Saucer", PrimitiveType.Cylinder, new Vector3(x, 0.87f, 1.5f), new Vector3(0.28f, 0.01f, 0.28f), Porcelain());
            }

            // Clock, stopped at ten to six.
            AddPrimitive(r, "ClockFace", PrimitiveType.Cylinder, new Vector3(1.2f, 3f, KitchenWallZ - 0.04f), new Vector3(0.6f, 0.02f, 0.6f), Porcelain())
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPrimitive(r, "HourHand", PrimitiveType.Cube, new Vector3(1.24f, 2.95f, KitchenWallZ - 0.07f), new Vector3(0.03f, 0.16f, 0.01f), Metal())
                .transform.localRotation = Quaternion.Euler(0f, 0f, 165f);
            AddPrimitive(r, "MinuteHand", PrimitiveType.Cube, new Vector3(1.1f, 3.08f, KitchenWallZ - 0.08f), new Vector3(0.02f, 0.24f, 0.01f), Metal())
                .transform.localRotation = Quaternion.Euler(0f, 0f, 60f);

            // Counter, kettle, shelf and tin.
            AddPrimitive(r, "Cupboards", PrimitiveType.Cube, new Vector3(3.7f, 0.45f, 2.8f), new Vector3(3.4f, 0.9f, 0.9f), cupboard);
            AddPrimitive(r, "Worktop", PrimitiveType.Cube, new Vector3(3.7f, 0.93f, 2.75f), new Vector3(3.5f, 0.06f, 1f), worktop);
            AddPrimitive(r, "Kettle", PrimitiveType.Sphere, new Vector3(4.1f, 1.18f, 2.6f), new Vector3(0.45f, 0.42f, 0.4f),
                EnsureMaterial("KettleRed", new Color(0.70f, 0.22f, 0.18f)));
            AddPrimitive(r, "KettleSpout", PrimitiveType.Cube, new Vector3(3.82f, 1.24f, 2.6f), new Vector3(0.2f, 0.06f, 0.06f),
                EnsureMaterial("KettleRed", new Color(0.70f, 0.22f, 0.18f))).transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            AddPrimitive(r, "Note", PrimitiveType.Cube, new Vector3(4.32f, 1.25f, 2.42f), new Vector3(0.14f, 0.18f, 0.01f),
                EnsureMaterial("Paper", new Color(0.93f, 0.90f, 0.82f)));
            AddPrimitive(r, "Shelf", PrimitiveType.Cube, new Vector3(2.6f, 2.1f, KitchenWallZ - 0.2f), new Vector3(1.6f, 0.06f, 0.36f), Wood());
            // The worktop of a kitchen someone cooked in: fruit, jars of this and that, pans on a rail, her coat on the door.
            FurnitureKit.FruitBowl(r, new Vector3(2.85f, 0.96f, 2.75f));
            FurnitureKit.Jars(r, new Vector3(4.55f, 0.96f, 3.05f), 3, 1);
            FurnitureKit.PanRail(r, new Vector3(5.75f, 2.35f, 0f), KitchenWallZ);
            FurnitureKit.HangingCoat(r, new Vector3(6.95f, 1.95f, KitchenWallZ - 0.2f), new Color(0.46f, 0.52f, 0.40f));
            AddPrimitive(r, "Tin", PrimitiveType.Cylinder, new Vector3(2.6f, 2.3f, KitchenWallZ - 0.22f), new Vector3(0.28f, 0.17f, 0.28f), tin);
            AddPrimitive(r, "Jar1", PrimitiveType.Cylinder, new Vector3(2.1f, 2.26f, KitchenWallZ - 0.22f), new Vector3(0.2f, 0.13f, 0.2f), Porcelain());
            AddPrimitive(r, "Jar2", PrimitiveType.Cylinder, new Vector3(3.1f, 2.24f, KitchenWallZ - 0.22f), new Vector3(0.18f, 0.11f, 0.18f), tablecloth);

            // Switches by the door, and the door itself.
            AddPrimitive(r, "Switches", PrimitiveType.Cube, new Vector3(5.6f, 1.4f, KitchenWallZ - 0.03f), new Vector3(0.5f, 0.16f, 0.03f), Porcelain());
            AddPrimitive(r, "Door", PrimitiveType.Cube, new Vector3(7.2f, 1.1f, KitchenWallZ - 0.12f), new Vector3(1.1f, 2.2f, 0.06f), Wood());

            // The pendant over the table: shade, bulb, its light at the bulb, and the pool it throws.
            (Renderer bulb, Light lamp, GameObject pool) = InteriorKit.AddPendant(r, new Vector3(0f, 3.3f, 1.7f), 3.3f, lit);
            parts.Windows.Add(bulb);
            parts.Lamps.Add(lamp);
            parts.Glows.Add(pool);
            if (lit)
                FurnitureKit.DustMotes(r, new Vector3(0f, 1.8f, 1.6f), new Vector3(1.8f, 1.6f, 0.8f), InteriorKit.LampColour);
            InteriorKit.FurnishKitchen(r, KitchenWallZ);
            InteriorKit.AddEndWalls(r, -11.2f, 11.2f, KitchenWallZ, wall);

            // A little cold light from the window, always on, so the room reads before the lamp is lit.
            var moonObject = new GameObject("WindowLight");
            moonObject.transform.SetParent(r, false);
            moonObject.transform.localPosition = new Vector3(-6f, 2.4f, 1.6f);
            var moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Point;
            moon.color = new Color(0.55f, 0.62f, 0.85f);
            moon.range = 9f;
            moon.intensity = 2.2f;
            return parts;
        }

        // Snapshots on the fridge: grandchildren in a garden, the sea, a wedding, a dog in the snow.
        static readonly Color[] PhotoColours =
        {
            new Color(0.46f, 0.58f, 0.36f), new Color(0.42f, 0.56f, 0.70f), new Color(0.80f, 0.74f, 0.66f), new Color(0.70f, 0.72f, 0.76f)
        };
        static readonly Color[] MagnetColours = { new Color(0.80f, 0.20f, 0.16f), new Color(0.94f, 0.70f, 0.18f), new Color(0.40f, 0.62f, 0.28f) };

        static void AddChair(Transform parent, Vector3 position, Material cushion)
        {
            // Legs, a cushioned seat and a slatted back, the back away from the camera.
            FurnitureKit.Chair(parent, position, Wood(), cushion, 0.6f, 1f);
        }

        // ---------------------------------------------------------------- station

        internal const float TrackZ = 5.2f;

        /// <summary>
        /// The platform, one lamp, a bench, a board, the track and a two-carriage train. Spots are added by each
        /// chapter. The train waits off to the right until a Yarn command brings it in.
        /// </summary>
        internal static StationTrain BuildStation(Transform area, string meshName, ChapterRig rig)
        {
            Material concrete = EnsureMaterial("Platform", new Color(0.52f, 0.51f, 0.50f));
            Material edge = EnsureMaterial("PlatformEdge", new Color(0.86f, 0.74f, 0.30f));
            Material ballast = EnsureMaterial("Ballast", new Color(0.30f, 0.28f, 0.27f));
            Material rail = EnsureMaterial("Rail", new Color(0.42f, 0.40f, 0.40f));
            Material sleeper = EnsureMaterial("Sleeper", new Color(0.26f, 0.20f, 0.16f));
            Material carriage = EnsureMaterial("Carriage", new Color(0.24f, 0.36f, 0.42f));
            Material stripe = EnsureMaterial("CarriageStripe", new Color(0.86f, 0.72f, 0.36f));
            Material field = FieldKit.PatchworkMaterial();

            AddGround(area, meshName, -40f, 40f, 3.6f, _ => 0f, concrete, EnsureMaterial("PlatformFace", new Color(0.26f, 0.26f, 0.30f)));
            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            Transform s = scenery.transform;
            AddPrimitive(s, "EdgeLine", PrimitiveType.Cube, new Vector3(0f, 0.005f, 3.3f), new Vector3(80f, 0.01f, 0.3f), edge);
            AddPrimitive(s, "TrackBed", PrimitiveType.Cube, new Vector3(0f, -1.15f, TrackZ), new Vector3(400f, 0.3f, 3.2f), ballast);
            AddPrimitive(s, "PlatformFace", PrimitiveType.Cube, new Vector3(0f, -0.55f, 3.62f), new Vector3(80f, 1.1f, 0.05f), concrete);
            for (int i = -60; i <= 60; i++)
                AddPrimitive(s, "Sleeper", PrimitiveType.Cube, new Vector3(i * 1.6f, -0.97f, TrackZ), new Vector3(0.3f, 0.08f, 2.4f), sleeper);
            foreach (float z in new[] { TrackZ - 0.72f, TrackZ + 0.72f })
                AddPrimitive(s, "Rail", PrimitiveType.Cube, new Vector3(0f, -0.88f, z), new Vector3(400f, 0.1f, 0.08f), rail);
            AddPrimitive(s, "FieldBeyond", PrimitiveType.Cube, new Vector3(0f, -0.9f, 60f), new Vector3(400f, 0.2f, 106f), field);
            ScatterTrees(s, 61, 30, new Rect(-60f, 14f, 120f, 50f), _ => -0.9f, AutumnFoliage());
            // Sheaves and bales in the field beyond the track, after the trees so they keep clear of them.
            FieldKit.ScatterFarBank(s, 62, new Rect(s.position.x - 100f, 10f, 200f, 102f), s.position.y - 0.8f, new Color(0.32f, 0.31f, 0.46f));
            AddDistantHills(s, EnsureMaterial("DuskHillFar", new Color(0.32f, 0.31f, 0.46f)), EnsureMaterial("DuskHill", new Color(0.24f, 0.25f, 0.38f)));

            // The shelter: a back wall on the far left end of the platform, and its roof.
            AddPrimitive(s, "ShelterBack", PrimitiveType.Cube, new Vector3(-9f, 1.3f, 3.1f), new Vector3(7f, 2.6f, 0.1f),
                EnsureMaterial("StationBrick", new Color(0.48f, 0.32f, 0.28f)));
            AddPrimitive(s, "ShelterRoof", PrimitiveType.Cube, new Vector3(-9f, 2.7f, 2.4f), new Vector3(7.6f, 0.12f, 1.8f), Metal());
            // The roof's painted fascia and the brackets that hold it, a notice case on the wall, a bin.
            AddPrimitive(s, "ShelterFascia", PrimitiveType.Cube, new Vector3(-9f, 2.64f, 1.5f), new Vector3(7.7f, 0.24f, 0.05f), EnsureMaterial("BusStopGreen", new Color(0.22f, 0.46f, 0.34f)));
            for (int i = 0; i < 4; i++)
                AddPrimitive(s, "Bracket", PrimitiveType.Cube, new Vector3(-12f + i * 2f, 2.42f, 2.75f), new Vector3(0.06f, 0.06f, 0.75f), Metal())
                    .transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            AddPrimitive(s, "NoticeCase", PrimitiveType.Cube, new Vector3(-6.4f, 1.5f, 3.03f), new Vector3(0.8f, 0.6f, 0.04f), Metal());
            AddPrimitive(s, "Notice", PrimitiveType.Cube, new Vector3(-6.4f, 1.5f, 3.0f), new Vector3(0.7f, 0.5f, 0.01f), EnsureUnlitMaterial("Paper", new Color(0.93f, 0.90f, 0.82f)));
            PropKit.LitterBin(s, new Vector3(-4.8f, 0f, 2.6f));
            // Along the rest of the platform, low things only, so the train behind is never hidden: the station's name,
            // planters of autumn flowers and a luggage trolley.
            PropKit.StationNameBoard(s, new Vector3(9.5f, 0f, 2.9f), "MAPLE VALLEY");
            PropKit.Planter(s, new Vector3(4.4f, 0f, 2.8f), 1);
            PropKit.Planter(s, new Vector3(13.6f, 0f, 2.8f), 2);
            PropKit.LuggageTrolley(s, new Vector3(16.5f, 0f, 2.6f));

            // The lamp, the only light on the platform.
            AddPrimitive(s, "LampPole", PrimitiveType.Cylinder, new Vector3(-2f, 1.9f, 2.4f), new Vector3(0.1f, 1.9f, 0.1f), Metal());
            AddPrimitive(s, "LampHead", PrimitiveType.Sphere, new Vector3(-2f, 3.8f, 2.2f), new Vector3(0.4f, 0.3f, 0.4f),
                EnsureUnlitMaterial("LampGlow", new Color(1f, 0.90f, 0.66f)));
            PaintKit.AddLightCone(s, new Vector3(-2f, 3.7f, 2.1f), 3.7f, 3f, new Color(1f, 0.86f, 0.52f));
            var lampObject = new GameObject("PlatformLight");
            lampObject.transform.SetParent(s, false);
            lampObject.transform.localPosition = new Vector3(-2f, 3.65f, 1.9f);
            var lamp = lampObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.82f, 0.56f);
            lamp.range = 10f;
            lamp.intensity = 6f;
            lamp.shadows = LightShadows.Soft;

            // The train: two carriages with lit windows, moving as one.
            var trainObject = new GameObject("Train");
            trainObject.transform.SetParent(area, false);
            var body = new GameObject("Body");
            body.transform.SetParent(trainObject.transform, false);
            body.transform.localPosition = new Vector3(70f, 0f, 0f);
            for (int car = 0; car < 2; car++)
            {
                float x = car * 15.5f;
                AddPrimitive(body.transform, "Carriage", PrimitiveType.Cube, new Vector3(x, 0.9f, TrackZ), new Vector3(15f, 3.4f, 2.8f), carriage);
                AddPrimitive(body.transform, "Roof", PrimitiveType.Cube, new Vector3(x, 2.66f, TrackZ), new Vector3(15f, 0.16f, 2.6f), Metal());
                AddPrimitive(body.transform, "Stripe", PrimitiveType.Cube, new Vector3(x, 0.05f, TrackZ - 1.41f), new Vector3(15f, 0.22f, 0.02f), stripe);
                for (int w = 0; w < 5; w++)
                    AddPrimitive(body.transform, "Window", PrimitiveType.Cube, new Vector3(x - 5.6f + w * 2.8f, 1.35f, TrackZ - 1.41f),
                        new Vector3(1.8f, 0.9f, 0.02f), Glow());
                AddPrimitive(body.transform, "Door", PrimitiveType.Cube, new Vector3(x + 7f, 0.55f, TrackZ - 1.41f), new Vector3(0.9f, 2.2f, 0.02f), Metal());
                foreach (float wheel in new[] { -5f, 5f })
                    AddPrimitive(body.transform, "Bogie", PrimitiveType.Cube, new Vector3(x + wheel, -0.62f, TrackZ), new Vector3(2.4f, 0.5f, 2.2f), Metal());
            }
            AddPrimitive(body.transform, "Headlight", PrimitiveType.Sphere, new Vector3(-7.52f, 0.2f, TrackZ - 0.8f), new Vector3(0.3f, 0.3f, 0.1f),
                EnsureUnlitMaterial("LampGlow", new Color(1f, 0.90f, 0.66f)));

            // The train moves, so none of it may be batched as static scenery.
            foreach (Transform part in trainObject.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;

            var rumble = trainObject.AddComponent<AudioSource>();
            rumble.clip = AudioKit.TrainRumble();
            rumble.loop = true;
            rumble.playOnAwake = false;
            rumble.volume = 0.7f;
            var train = trainObject.AddComponent<StationTrain>();
            Set(train, "body", body.transform);
            Set(train, "rumble", rumble);
            Set(rig.SetPieces, "train", train);
            return train;
        }

        /// <summary>The bench under the lamp, as a spot.</summary>
        internal static void AddPlatformBench(Transform area, float x, string node)
        {
            GameObject bench = AddSpot(area, "Bench", x, 0f, "Sit", node, 0.9f, 1.5f);
            AddBench(bench.transform);
        }

        /// <summary>The departures board, as a spot.</summary>
        internal static void AddBoard(Transform area, float x, string prompt, string node)
        {
            GameObject board = AddSpot(area, "Board", x, 0f, prompt, node, 0.9f, 2.8f);
            PropKit.DeparturesBoard(board.transform, new Vector3(0f, 0f, 2.6f));
        }

        // ---------------------------------------------------------------- minigame pieces

        /// <summary>
        /// Tea-steeping on the HUD canvas, with Chapter 4's or Chapter 5's numbers as the default and as the named entry
        /// Yarn steps use: <c>tea</c> in Chapter 4, <c>tea_alone</c> in Chapter 5.
        /// </summary>
        internal static void AddTeaSteeping(ChapterRig rig, InputActionAsset input, bool alone)
        {
            (TeaSteepingConfig together, TeaSteepingConfig aloneConfig) = TeaSteepingSceneBuilder.EnsureTeaConfigs();
            TeaSteepingMinigame tea = TeaSteepingSceneBuilder.BuildTeaSteeping(rig.Canvas.transform, input);
            Set(rig.Controller, "minigame", tea);
            Set(rig.Controller, "config", alone ? aloneConfig : together);
            AddNamed(rig.Controller, alone ? TeaSteepingSceneBuilder.AloneId : TeaSteepingSceneBuilder.TogetherId, tea, alone ? aloneConfig : together);
        }

        /// <summary>Chapter 4's river: faster, choppier, the same three throws with more in the water, and no demonstration.</summary>
        internal static StoneSkippingConfig EnsureStoneConfigCh4()
        {
            string path = $"{Root}/Data/Minigames/StoneSkipping_Ch4.asset";
            var config = AssetDatabase.LoadAssetAtPath<StoneSkippingConfig>(path);
            if (config != null)
            {
                SceneKit.MigrateStoneConfig(config, "Ch4_Stones", c => c.ApplyChapter4());
                return config;
            }

            config = StoneSkippingConfig.CreateChapter4();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        internal static void AddNamed(MinigameController controller, string id, MinigameBase minigame, MinigameConfig config)
        {
            var serialized = new SerializedObject(controller);
            SerializedProperty named = serialized.FindProperty("named");
            named.arraySize++;
            SerializedProperty entry = named.GetArrayElementAtIndex(named.arraySize - 1);
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("minigame").objectReferenceValue = minigame;
            entry.FindPropertyRelative("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>House lights the Yarn command <c>&lt;&lt;lights_on&gt;&gt;</c> switches on.</summary>
        internal static HouseLights AddHouseLights(ChapterRig rig, IEnumerable<Renderer> windows, IEnumerable<Light> lamps, IEnumerable<GameObject> glows)
        {
            var lights = rig.Chapter.gameObject.AddComponent<HouseLights>();
            SetArray(lights, "windows", new List<Renderer>(windows).ToArray());
            SetArray(lights, "lamps", new List<Light>(lamps).ToArray());
            SetArray(lights, "glows", new List<GameObject>(glows).ToArray());
            Set(lights, "dark", DarkWindow());
            Set(lights, "lit", Glow());
            Set(rig.SetPieces, "lights", lights);
            return lights;
        }
    }
}
