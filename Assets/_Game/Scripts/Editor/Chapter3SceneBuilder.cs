using Leaving.Minigames.LeafCatching;
using Leaving.Minigames.MapTracing;
using Leaving.Player;
using Leaving.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Builds the greybox Chapter 3 scene: the bus stop, the street, the park, and the bedroom at home.
    /// Rebuilding replaces the scene file.
    /// </summary>
    public static class Chapter3SceneBuilder
    {
        const string ScenePath = Root + "/Scenes/Chapter3.unity";
        const string Chapter2ScenePath = Root + "/Scenes/Chapter2.unity";

        // Area origins, far enough apart that nothing overlaps while editing.
        const float StreetX = 1000f, ParkX = 2000f, BedroomX = 3000f;
        // The park maple, relative to the park.
        const float MapleX = 3f;

        [MenuItem("Leaving/Build/Chapter 3 Scene")]
        public static void BuildChapter3()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();

            // Dusk: cool, dim light from behind the camera's left, and a blue ambient.
            BuildLighting(EnsureSkyMaterial("SkyDusk", PaintSkyDusk), new Color(0.44f, 0.46f, 0.60f),
                new Color(0.66f, 0.66f, 0.88f), 0.8f, new Vector3(35f, 160f, 0f));

            var areas = new GameObject("Areas");
            Area busStop = AddArea(areas.transform, "BusStop", "The bus stop", 0f, -12f, 12f);
            Area street = AddArea(areas.transform, "Street", "The street", StreetX, -14f, 14f);
            Area park = AddArea(areas.transform, "Park", "The park", ParkX, -12f, 12f);
            Area bedroom = AddBedroom(areas.transform, BedroomX, "Ch3", new Color(0.85f, 0.62f, 0.30f), Keepsake.Leaf, Keepsake.Stone);

            BuildBusStop(busStop.transform);
            BuildStreet(street.transform);
            Interactable someone = BuildPark(park.transform);

            ChapterRig rig = BuildChapterRig(input, "Chapter3", new Vector3(-8f, 0f, 0f),
                new[] { busStop, street, park, bedroom }, busStop, "Chapter4", string.Empty);

            // Leaf-catching under the park maple. It sits outside the areas so its pool is ready before the park is visited.
            LeafCatchingMinigame minigame = BuildLeafCatching(ParkX + MapleX - 2f, 0f, rig.Player.CatchZone, input);
            Set(rig.Controller, "minigame", minigame);
            Set(rig.Controller, "config", EnsureChapter3LeafConfig());
            BuildLeafHud(rig.Canvas.transform, minigame);

            // Map-tracing, started by name from the opening; leaf-catching stays the default.
            MapTracingConfig mapConfig = EnsureMapConfig();
            MapTracingMinigame map = BuildMapTracing(rig, input, mapConfig);
            var controller = new SerializedObject(rig.Controller);
            SerializedProperty named = controller.FindProperty("named");
            named.arraySize = 1;
            SerializedProperty entry = named.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("id").stringValue = "map_tracing";
            entry.FindPropertyRelative("minigame").objectReferenceValue = map;
            entry.FindPropertyRelative("config").objectReferenceValue = mapConfig;
            controller.ApplyModifiedPropertiesWithoutUndo();
            // The fader was added before the leaf HUD; it must stay on top of it.
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();

            AddExit(rig.Areas, busStop, 11.5f, 0f, "Walk to the street", street, -12f);
            AddExit(rig.Areas, street, -13.5f, 0f, "Back to the bus stop", busStop, 10f);
            AddExit(rig.Areas, street, 13.5f, 0f, "Go into the park", park, -10.2f);
            AddExit(rig.Areas, park, -11.5f, 0f, "Back to the street", street, 12f);
            // Home is the second house along the street, between the mailbox and the bicycle. It stays clear of the
            // bus-stop end so arriving from the bus stop does not land in its prompt.
            AddExit(rig.Areas, street, -6.25f, 0f, "Go home", bedroom, BedroomArrivalX);
            AddExit(rig.Areas, bedroom, BedroomDoorX, 0f, "Go outside", street, -7.5f);

            AddEstablishingShot(new Vector3(0f, 5f, -22f), new Vector3(6f, 0f, 0f), rig.Player.Movement);
            AddDialogueCamera(new Vector3(ParkX + 0.2f, 1.1f, -5.2f), someone, rig.Bridge, rig.Controller);

            AudioKit.AddAmbience(busStop.transform, AudioKit.Street(), 0.45f);
            AudioKit.AddAmbience(street.transform, AudioKit.Street(), 0.45f);
            AudioKit.AddAmbience(park.transform, AudioKit.Wind(), 0.4f);
            AudioKit.AddAmbience(bedroom.transform, AudioKit.Room(), 0.4f);
            AudioKit.AddMusic(rig, AudioKit.MusicNeighborhood(), 0.3f);

            CharacterKit.TintCharacters(new Color(0.80f, 0.80f, 0.94f));
            FinishScene(scene, ScenePath);
            AddToBuildSettingsAfter(ScenePath, Chapter2ScenePath);
        }

        static float Flat(float x) => 0f;

        static Material Pavement() => EnsureMaterial("Pavement", new Color(0.50f, 0.49f, 0.47f));
        static Material Kerb() => EnsureMaterial("Kerb", new Color(0.34f, 0.33f, 0.33f));
        static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        static Material Glow() => EnsureUnlitMaterial("WindowGlow", new Color(1f, 0.84f, 0.45f));
        static Material DarkWindow() => EnsureMaterial("WindowDark", new Color(0.12f, 0.13f, 0.18f));

        // ---------------------------------------------------------------- areas

        static void BuildBusStop(Transform area)
        {
            AddGround(area, "Ch3_BusStop_Ground", -34f, 34f, 3f, Flat, Pavement(), Kerb());

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);

            // The road runs behind the pavement, with the shops on its far side.
            AddPrimitive(scenery.transform, "Road", PrimitiveType.Cube, new Vector3(0f, -0.15f, 8f), new Vector3(400f, 0.1f, 10f),
                EnsureMaterial("Asphalt", new Color(0.19f, 0.19f, 0.22f)));
            AddPrimitive(scenery.transform, "FarPavement", PrimitiveType.Cube, new Vector3(0f, -0.05f, 60f), new Vector3(400f, 0.1f, 94f), Pavement());

            Material brick = EnsureMaterial("ShopBrick", new Color(0.50f, 0.34f, 0.30f));
            Material plaster = EnsureMaterial("ShopPlaster", new Color(0.66f, 0.62f, 0.56f));
            AddPrimitive(scenery.transform, "Shop", PrimitiveType.Cube, new Vector3(3f, 3.5f, 18f), new Vector3(12f, 7f, 8f), brick);
            AddPrimitive(scenery.transform, "Shutter", PrimitiveType.Cube, new Vector3(3f, 1.7f, 13.95f), new Vector3(7f, 3.2f, 0.1f),
                EnsureMaterial("Shutter", new Color(0.46f, 0.48f, 0.52f)));
            AddPrimitive(scenery.transform, "ShopSign", PrimitiveType.Cube, new Vector3(3f, 4.1f, 13.9f), new Vector3(7.6f, 0.9f, 0.14f), Metal());
            AddPrimitive(scenery.transform, "BuildingLeft", PrimitiveType.Cube, new Vector3(-12f, 5f, 19f), new Vector3(16f, 10f, 10f), plaster);
            AddPrimitive(scenery.transform, "BuildingLeftWindow1", PrimitiveType.Cube, new Vector3(-15f, 6.5f, 13.95f), new Vector3(1.8f, 2f, 0.1f), Glow());
            AddPrimitive(scenery.transform, "BuildingLeftWindow2", PrimitiveType.Cube, new Vector3(-9f, 6.5f, 13.95f), new Vector3(1.8f, 2f, 0.1f), DarkWindow());
            AddPrimitive(scenery.transform, "BuildingRight", PrimitiveType.Cube, new Vector3(20f, 4f, 19f), new Vector3(18f, 8f, 10f), plaster);
            AddPrimitive(scenery.transform, "BuildingRightWindow", PrimitiveType.Cube, new Vector3(17f, 5f, 13.95f), new Vector3(1.8f, 2f, 0.1f), Glow());
            AddPrimitive(scenery.transform, "BuildingFar", PrimitiveType.Cube, new Vector3(-40f, 9f, 40f), new Vector3(30f, 18f, 14f), brick);
            AddPrimitive(scenery.transform, "BuildingFar2", PrimitiveType.Cube, new Vector3(46f, 7f, 44f), new Vector3(34f, 14f, 14f), brick);
            AddDuskHills(scenery.transform);

            // The shelter stands between the pavement and the road.
            GameObject timetable = AddSpot(area, "Timetable", -2f, 0f, "Read the timetable", "Ch3_Timetable", 1f, 2.3f);
            AddPrimitive(timetable.transform, "ShelterBack", PrimitiveType.Cube, new Vector3(-1.4f, 1.2f, 2.3f), new Vector3(4.4f, 2.2f, 0.08f),
                EnsureMaterial("ShelterGlass", new Color(0.58f, 0.66f, 0.72f)));
            AddPrimitive(timetable.transform, "ShelterRoof", PrimitiveType.Cube, new Vector3(-1.4f, 2.4f, 1.7f), new Vector3(4.8f, 0.1f, 1.6f), Metal());
            AddPrimitive(timetable.transform, "ShelterPostLeft", PrimitiveType.Cylinder, new Vector3(-3.6f, 1.2f, 1.1f), new Vector3(0.1f, 1.2f, 0.1f), Metal());
            AddPrimitive(timetable.transform, "ShelterPostRight", PrimitiveType.Cylinder, new Vector3(0.8f, 1.2f, 1.1f), new Vector3(0.1f, 1.2f, 0.1f), Metal());
            AddPrimitive(timetable.transform, "ShelterSeat", PrimitiveType.Cube, new Vector3(-1.8f, 0.5f, 2f), new Vector3(2.6f, 0.1f, 0.4f), Metal());
            AddPrimitive(timetable.transform, "Board", PrimitiveType.Cube, new Vector3(0f, 1.5f, 2.22f), new Vector3(0.9f, 1.2f, 0.06f),
                EnsureUnlitMaterial("Paper", new Color(0.86f, 0.84f, 0.76f)));

            // Nothing stands here; the prompt is the marker.
            AddSpot(area, "ShopView", 3.5f, 0f, "Look across the road", "Ch3_Shop", 1.2f, 2.1f);

            GameObject lamp = AddSpot(area, "LampPost", 8f, 0f, "Look", "Ch3_Lamp", 1f, 2.6f);
            AddLamp(lamp.transform, new Vector3(0f, 0f, 2.2f));
        }

        static void BuildStreet(Transform area)
        {
            AddGround(area, "Ch3_Street_Ground", -36f, 36f, 3.2f, Flat, Pavement(), Kerb());

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            AddPrimitive(scenery.transform, "Gardens", PrimitiveType.Cube, new Vector3(0f, -0.05f, 60f), new Vector3(400f, 0.1f, 113.6f),
                EnsureMaterial("DuskGrass", new Color(0.30f, 0.36f, 0.26f)));

            Material fence = EnsureMaterial("FencePaint", new Color(0.74f, 0.72f, 0.68f));
            Material[] walls =
            {
                EnsureMaterial("HouseWall", new Color(0.88f, 0.80f, 0.66f)),
                EnsureMaterial("HouseWallBlue", new Color(0.58f, 0.66f, 0.72f)),
                EnsureMaterial("HouseWallSage", new Color(0.62f, 0.68f, 0.56f))
            };
            Material roof = EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f));

            // A row of houses. The one at index 3 has nobody home.
            const int darkHouse = 3;
            for (int i = 0; i < 5; i++)
            {
                float x = -14f + i * 7f;
                bool dark = i == darkHouse;
                AddHouse(scenery.transform, dark ? "DarkHouse" : "House", new Vector3(x, 0f, 9.5f), new Vector3(5.6f, 4.2f, 5f),
                    dark ? EnsureMaterial("HouseWallGrey", new Color(0.46f, 0.46f, 0.48f)) : walls[i % walls.Length], roof,
                    dark ? DarkWindow() : Glow());
                // A fence along the front of each garden, with a gap for the gate.
                AddPrimitive(scenery.transform, "FenceLeft", PrimitiveType.Cube, new Vector3(x - 1.9f, 0.45f, 3.4f), new Vector3(2.6f, 0.9f, 0.08f), fence);
                AddPrimitive(scenery.transform, "FenceRight", PrimitiveType.Cube, new Vector3(x + 1.9f, 0.45f, 3.4f), new Vector3(2.6f, 0.9f, 0.08f), fence);
            }
            AddPrimitive(scenery.transform, "HouseBehind1", PrimitiveType.Cube, new Vector3(-20f, 4f, 30f), new Vector3(14f, 8f, 8f), walls[1]);
            AddPrimitive(scenery.transform, "HouseBehind2", PrimitiveType.Cube, new Vector3(8f, 5f, 34f), new Vector3(18f, 10f, 8f), walls[2]);
            AddPrimitive(scenery.transform, "HouseBehind3", PrimitiveType.Cube, new Vector3(30f, 4f, 30f), new Vector3(14f, 8f, 8f), walls[0]);
            AddDuskHills(scenery.transform);
            AddLamp(scenery.transform, new Vector3(-6.5f, 0f, 2.6f));
            AddLamp(scenery.transform, new Vector3(10.5f, 0f, 2.6f));

            GameObject mailbox = AddSpot(area, "Mailbox", -9f, 0f, "Look", "Ch3_Mailbox", 1f, 1.9f);
            AddPrimitive(mailbox.transform, "Post", PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 1.8f), new Vector3(0.1f, 0.5f, 0.1f), Metal());
            AddPrimitive(mailbox.transform, "Box", PrimitiveType.Cube, new Vector3(0f, 1.15f, 1.8f), new Vector3(0.5f, 0.4f, 0.7f),
                EnsureMaterial("MailboxRed", new Color(0.66f, 0.20f, 0.16f)));

            GameObject bicycle = AddSpot(area, "Bicycle", -3.5f, 0f, "Look", "Ch3_Bicycle", 1f, 1.8f);
            // Two wheels on edge and a frame, leaning on the fence.
            foreach (float wheelX in new[] { -0.55f, 0.55f })
            {
                GameObject wheel = AddPrimitive(bicycle.transform, "Wheel", PrimitiveType.Cylinder, new Vector3(wheelX, 0.36f, 3f), new Vector3(0.72f, 0.03f, 0.72f), Metal());
                wheel.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            }
            AddPrimitive(bicycle.transform, "Frame", PrimitiveType.Cube, new Vector3(0f, 0.62f, 3.08f), new Vector3(1.1f, 0.06f, 0.06f),
                EnsureMaterial("BicycleBlue", new Color(0.24f, 0.36f, 0.52f)));
            AddPrimitive(bicycle.transform, "Seat", PrimitiveType.Cube, new Vector3(-0.3f, 0.86f, 3.12f), new Vector3(0.3f, 0.06f, 0.14f), Metal());
            AddPrimitive(bicycle.transform, "Handlebar", PrimitiveType.Cube, new Vector3(0.5f, 0.92f, 3.12f), new Vector3(0.06f, 0.06f, 0.5f), Metal());

            GameObject chalk = AddSpot(area, "ChalkDrawing", 2f, 0f, "Look at the drawing", "Ch3_Chalk", 1f, 1.3f);
            Material chalkWhite = EnsureUnlitMaterial("Chalk", new Color(0.82f, 0.82f, 0.80f));
            // Hopscotch squares, flat on the pavement.
            for (int i = 0; i < 4; i++)
                AddPrimitive(chalk.transform, "Square", PrimitiveType.Cube, new Vector3(-0.75f + i * 0.5f, 0.006f, 0.9f), new Vector3(0.42f, 0.004f, 0.42f), chalkWhite);

            // The gate of the dark house.
            float gateX = -14f + darkHouse * 7f;
            GameObject gate = AddSpot(area, "Gate", gateX, 0f, "Look at the gate", "Ch3_Gate", 1f, 1.9f);
            AddPrimitive(gate.transform, "PostLeft", PrimitiveType.Cube, new Vector3(-0.6f, 0.6f, 3.4f), new Vector3(0.16f, 1.2f, 0.16f), fence);
            AddPrimitive(gate.transform, "PostRight", PrimitiveType.Cube, new Vector3(0.6f, 0.6f, 3.4f), new Vector3(0.16f, 1.2f, 0.16f), fence);
            AddPrimitive(gate.transform, "Gate", PrimitiveType.Cube, new Vector3(0f, 0.5f, 3.4f), new Vector3(1.04f, 0.9f, 0.05f), Metal());
        }

        static Interactable BuildPark(Transform area)
        {
            Material grass = EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            AddGround(area, "Ch3_Park_Ground", -34f, 34f, 90f, Flat, grass, earth);

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            AddMaple(scenery.transform, new Vector3(MapleX, 0f, 2.2f));
            ScatterTrees(scenery.transform, 41, 34, new Rect(-34f, 12f, 68f, 70f), Flat, AutumnFoliage());
            AddLamp(scenery.transform, new Vector3(9f, 0f, 2.4f));
            AddDuskHills(scenery.transform);

            GameObject bench = AddSpot(area, "Bench", -4f, 0f, "Sit", "Ch3_Bench", 1f, 1.5f);
            AddBench(bench.transform);

            GameObject swing = AddSpot(area, "Swing", -9f, 0f, "Look", "Ch3_Swing", 1.1f, 2.6f);
            AddPrimitive(swing.transform, "PostLeft", PrimitiveType.Cylinder, new Vector3(-1.1f, 1.3f, 2f), new Vector3(0.1f, 1.3f, 0.1f), Metal());
            AddPrimitive(swing.transform, "PostRight", PrimitiveType.Cylinder, new Vector3(1.1f, 1.3f, 2f), new Vector3(0.1f, 1.3f, 0.1f), Metal());
            AddPrimitive(swing.transform, "Bar", PrimitiveType.Cube, new Vector3(0f, 2.6f, 2f), new Vector3(2.4f, 0.1f, 0.1f), Metal());
            AddPrimitive(swing.transform, "ChainLeft", PrimitiveType.Cube, new Vector3(-0.3f, 1.6f, 2f), new Vector3(0.03f, 2f, 0.03f), Metal());
            AddPrimitive(swing.transform, "ChainRight", PrimitiveType.Cube, new Vector3(0.3f, 1.6f, 2f), new Vector3(0.03f, 2f, 0.03f), Metal());
            AddPrimitive(swing.transform, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.6f, 2f), new Vector3(0.7f, 0.05f, 0.25f),
                EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f)));

            AddSpot(area, "Maple", MapleX, 0f, "Look", "Ch3_Maple", 0.9f, 2.4f);

            // Someone waits under the maple.
            return AddCompanion(area, new Vector3(MapleX - 2.2f, 0f, 0.6f), "Ch3_Someone");
        }

        // ---------------------------------------------------------------- shared scenery

        /// <summary>A street lamp, lit. The position is its foot.</summary>
        static void AddLamp(Transform parent, Vector3 localPosition)
        {
            var lamp = new GameObject("Lamp");
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = localPosition;
            AddPrimitive(lamp.transform, "Pole", PrimitiveType.Cylinder, new Vector3(0f, 1.9f, 0f), new Vector3(0.1f, 1.9f, 0.1f), Metal());
            AddPrimitive(lamp.transform, "Arm", PrimitiveType.Cube, new Vector3(0f, 3.8f, -0.4f), new Vector3(0.08f, 0.08f, 0.9f), Metal());
            AddPrimitive(lamp.transform, "Light", PrimitiveType.Sphere, new Vector3(0f, 3.66f, -0.8f), new Vector3(0.36f, 0.26f, 0.36f),
                EnsureUnlitMaterial("LampGlow", new Color(1f, 0.90f, 0.66f)));
            PaintKit.AddLightCone(lamp.transform, new Vector3(0f, 3.6f, -0.85f), 3.6f, 2.6f, new Color(1f, 0.86f, 0.52f));
        }

        static void AddDuskHills(Transform parent)
        {
            Material hill = EnsureMaterial("DuskHill", new Color(0.24f, 0.25f, 0.38f));
            AddDistantHills(parent, EnsureMaterial("DuskHillFar", new Color(0.32f, 0.31f, 0.46f)), hill);
        }
    }
}
