using Leaving.Minigames.StoneSkipping;
using Leaving.Player;
using Leaving.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Leaving.EditorTools.SceneKit;
using static Leaving.EditorTools.ValleyKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Builds Chapter 4, the house with the lights: the lane outside Wren's dark house, her kitchen, the river,
    /// the station, and the bedroom at home. Tea-steeping is the chapter's minigame; stone-skipping returns on a
    /// faster river as <c>stones_fast</c>. The chapter ends on the train. Rebuilding replaces the scene file.
    /// </summary>
    public static class Chapter4SceneBuilder
    {
        const string ScenePath = Root + "/Scenes/Chapter4.unity";
        const string Chapter3ScenePath = Root + "/Scenes/Chapter3.unity";
        internal const string StonesId = "stones_fast";

        const float KitchenX = 1000f, RiverX = 2000f, StationX = 3000f, BedroomX = 4000f;

        [MenuItem("Leaving/Build/Chapter 4 Scene")]
        public static void BuildChapter4()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();

            // Late dusk, colder than Chapter 3: the valley has no lights to warm it.
            BuildLighting(EnsureSkyMaterial("SkyDusk", PaintSkyDusk), new Color(0.38f, 0.40f, 0.54f),
                new Color(0.62f, 0.64f, 0.90f), 0.7f, new Vector3(30f, 150f, 0f));

            var areas = new GameObject("Areas");
            Area lane = AddArea(areas.transform, "Lane", "Wren's lane", 0f, -12f, 12f);
            Area kitchen = AddArea(areas.transform, "Kitchen", "Wren's kitchen", KitchenX, -9f, 9f);
            Area river = AddArea(areas.transform, "River", "The river", RiverX, -12f, 12f);
            Area station = AddArea(areas.transform, "Station", "The station", StationX, -13f, 13f);
            Area bedroom = AddBedroom(areas.transform, BedroomX, "Ch4", new Color(0.10f, 0.12f, 0.24f), Keepsake.Leaf, Keepsake.Stone, Keepsake.Map);
            Area street = StreetKit.AddStreet(areas.transform, 5000f, 4, "Ch4");

            BuildLane(lane.transform);
            BuildKitchen(kitchen.transform);
            BuildRiver(river.transform);

            ChapterRig rig = BuildChapterRig(input, "Chapter4", StreetKit.StartPosition(street),
                new[] { street, lane, kitchen, river, station, bedroom }, street, "Chapter5", "The next autumn");
            Interactable stationSomeone = BuildStationArea(station.transform, rig);

            AddTeaSteeping(rig, input, false);
            StoneSkippingConfig stoneConfig = EnsureStoneConfigCh4();
            StoneSkippingMinigame stones = BuildStoneSkipping(river.transform, RiverX + 4.6f, stoneConfig, rig, input);
            AddNamed(rig.Controller, StonesId, stones, stoneConfig);
            BuildStoneHud(rig.Canvas.transform, stones);
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();

            // Lane, left to right: station, hill view, home, mailbox, Someone at the gate, the door, the house, the river.
            AddExit(rig.Areas, lane, -11f, 0f, "Walk to the station", station, 10.5f);
            AddExit(rig.Areas, lane, 2.2f, 0f, "Go inside", kitchen, 5.4f);
            AddExit(rig.Areas, lane, 11f, 0f, "Go down to the river", river, -10.2f);
            AddExit(rig.Areas, kitchen, 7.2f, 0f, "Go outside", lane, 3.9f);
            AddExit(rig.Areas, river, -11.5f, RiverHeight(-11.5f), "Back up to the lane", lane, 9.4f);
            AddExit(rig.Areas, station, 12f, 0f, "Walk back to the lane", lane, -9.4f);
            StreetKit.Connect(rig.Areas, street, bedroom, lane, -3.9f, -5.5f, 0f, "Walk down to the valley");

            AudioKit.AddAmbience(lane.transform, AudioKit.Wind(), 0.45f);
            AudioKit.AddAmbience(kitchen.transform, AudioKit.Kitchen(), 0.5f);
            AudioKit.AddAmbience(river.transform, AudioKit.River(), 0.55f);
            AudioKit.AddAmbience(station.transform, AudioKit.Station(), 0.5f);
            AudioKit.AddAmbience(bedroom.transform, AudioKit.Room(), 0.4f);
            AudioKit.AddMusic(rig, AudioKit.MusicLeaving(), 0.28f);

            AddEstablishingShot(new Vector3(5004f, 5f, -22f), new Vector3(6f, 0f, 0f), rig.Player.Movement);
            AddDialogueCamera(new Vector3(StationX + 2.6f, 1.1f, -5.4f), stationSomeone, rig.Bridge, rig.Controller);

            EdgeKit.MarkEdges();
            MoodKit.Apply(MoodKit.Night);
            CharacterKit.TintCharacters(new Color(0.74f, 0.76f, 0.92f));
            FinishScene(scene, ScenePath);
            AddToBuildSettingsAfter(ScenePath, Chapter3ScenePath);
        }

        static float RiverHeight(float x) =>
            Mathf.Lerp(1f, 0.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-6f, 2f, x)));

        // ---------------------------------------------------------------- areas

        static void BuildLane(Transform area)
        {
            Material grass = EnsureMaterial("DuskGrass", new Color(0.30f, 0.36f, 0.26f));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            AddGround(area, "Ch4_Lane_Ground", -40f, 40f, 90f, _ => 0f, grass, earth);

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            Transform s = scenery.transform;
            Material fence = EnsureMaterial("FencePaint", new Color(0.74f, 0.72f, 0.68f));
            Material path = EnsureMaterial("Gravel", new Color(0.46f, 0.42f, 0.38f));

            // Wren's house, every window dark, behind its garden fence.
            AddHouse(s, "WrensHouse", new Vector3(3f, 0f, 10f), new Vector3(9f, 5.4f, 7f),
                EnsureMaterial("HouseWall", new Color(0.88f, 0.80f, 0.66f)), EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f)), DarkWindow());
            AddPrimitive(s, "Chimney", PrimitiveType.Cube, new Vector3(5.5f, 7.6f, 10.5f), new Vector3(0.9f, 2.4f, 0.9f), EnsureMaterial("HouseDark", new Color(0.30f, 0.21f, 0.17f)));
            AddPrimitive(s, "GardenPath", PrimitiveType.Cube, new Vector3(2.2f, 0.01f, 5f), new Vector3(1.4f, 0.02f, 4.6f), path);
            foreach (float x in new[] { -6f, 9.5f })
                AddPrimitive(s, "Fence", PrimitiveType.Cube, new Vector3(x + (x < 0 ? 3.6f : -3.6f), 0.45f, 2.8f), new Vector3(7.2f, 0.9f, 0.08f), fence);
            AddPrimitive(s, "GatePostLeft", PrimitiveType.Cube, new Vector3(1.4f, 0.6f, 2.8f), new Vector3(0.16f, 1.2f, 0.16f), fence);
            AddPrimitive(s, "GatePostRight", PrimitiveType.Cube, new Vector3(3f, 0.6f, 2.8f), new Vector3(0.16f, 1.2f, 0.16f), fence);
            AddPrimitive(s, "Gate", PrimitiveType.Cube, new Vector3(2.2f, 0.5f, 2.8f), new Vector3(1.4f, 0.9f, 0.05f), Metal());

            // The hill above the valley, with its maple, black against the sky.
            Material hill = EnsureMaterial("DuskHill", new Color(0.24f, 0.25f, 0.38f));
            AddPrimitive(s, "TheHill", PrimitiveType.Sphere, new Vector3(-60f, 0f, 170f), new Vector3(240f, 100f, 130f), hill);
            AddPrimitive(s, "TheHillMaple", PrimitiveType.Sphere, new Vector3(-60f, 52f, 168f), new Vector3(13f, 9f, 11f),
                EnsureMaterial("MapleNight", new Color(0.36f, 0.16f, 0.14f)));
            ScatterTrees(s, 71, 36, new Rect(-40f, 18f, 80f, 60f), _ => 0f, AutumnFoliage());
            AddDistantHills(s, EnsureMaterial("DuskHillFar", new Color(0.32f, 0.31f, 0.46f)), hill);

            AddSpot(area, "HillView", -8f, 0f, "Look up at the hill", "Ch4_HillView", 0.9f, 2.1f);
            GameObject mailbox = AddSpot(area, "Mailbox", -2.8f, 0f, "Look", "Ch4_Mailbox", 0.6f, 1.9f);
            PropKit.Mailbox(mailbox.transform, new Vector3(0f, 0f, 1.8f), EnsureMaterial("MailboxGreen", new Color(0.26f, 0.40f, 0.30f)), "W. HOLLIS");
            AddSpot(area, "DarkHouse", 4.6f, 0f, "Look at the house", "Ch4_DarkHouse", 0.8f, 2.4f);

            // Someone waits at the gate.
            AddCompanion(area, new Vector3(0f, 0f, 0.6f), "Ch4_Someone");
        }

        static void BuildKitchen(Transform area)
        {
            ValleyKit.BuildKitchen(area, new Color(0.30f, 0.30f, 0.52f), true);
            AddSpot(area, "KitchenWindow", -6f, 0f, "Look out", "Ch4_KitchenWindow", 0.8f, 2.4f);
            AddSpot(area, "Fridge", -3.6f, 0f, "Look", "Ch4_Fridge", 0.7f, 2.6f);
            AddSpot(area, "Clock", 1.2f, 0f, "Look", "Ch4_Clock", 0.5f, 3.6f);
            AddSpot(area, "Tin", 2.6f, 0f, "Look", "Ch4_Tin", 0.5f, 2.8f);
            AddSpot(area, "Kettle", 4f, 0f, "Read the note", "Ch4_Note", 0.6f, 1.9f);
            AddCompanion(area, new Vector3(-1.4f, 0f, 0.6f), "Ch4_Someone_Kitchen");
        }

        static void BuildRiver(Transform area)
        {
            Material grass = EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            AddGround(area, "Ch2_Bank_Ground", -35f, 35f, 3.5f, RiverHeight, grass, earth);

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            Transform s = scenery.transform;
            // High water, darker and closer to the top of the bank than in Chapter 2.
            AddPrimitive(s, "Water", PrimitiveType.Cube, new Vector3(0f, 0.05f, 3.5f + 50f), new Vector3(700f, 0.1f, 100f),
                EnsureWaterMaterial("RiverNight", new Color(0.20f, 0.23f, 0.33f), new Color(0.46f, 0.44f, 0.62f),
                    new Color(0.11f, 0.12f, 0.19f), new Color(0.06f, 0.08f, 0.14f)));
            AddPrimitive(s, "FarBank", PrimitiveType.Cube, new Vector3(0f, 0f, 103.5f + 150f), new Vector3(700f, 4f, 300f),
                FieldKit.PatchworkMaterial());
            ScatterTrees(s, 81, 26, new Rect(-150f, 110f, 300f, 60f), _ => 2f, AutumnFoliage());
            // Sheaves and bales in the far fields, after the trees so they keep clear of them.
            FieldKit.ScatterFarBank(s, 82, new Rect(s.position.x - 100f, 108f, 200f, 56f), s.position.y + 2f, new Color(0.32f, 0.31f, 0.46f));
            AddDistantHills(s, EnsureMaterial("DuskHillFar", new Color(0.32f, 0.31f, 0.46f)), EnsureMaterial("DuskHill", new Color(0.24f, 0.25f, 0.38f)));

            // The bank itself: a willow leaning out, bushes, reeds at the edge, rocks the water runs over, a mooring
            // post with a rope, and leaves blown down to the water.
            PaintKit.AddTrunk(s, "WillowTrunk", new Vector3(-8.5f, RiverHeight(-8.5f), 2.6f), 0.5f, 4.2f, new Color(0.24f, 0.20f, 0.18f));
            PaintKit.AddCanopy(s, "Willow", new Vector3(-8.2f, RiverHeight(-8.5f) + 4.2f, 2.5f), 4.2f, 3.4f, new Color(0.36f, 0.42f, 0.30f), 4);
            foreach (float x in new[] { -4.5f, 3.5f, 9.5f })
                PaintKit.AddBush(s, "BankBush", new Vector3(x, RiverHeight(x) - 0.05f, 2.9f), 2f, 1.3f, new Color(0.40f, 0.40f, 0.26f), (int)(x + 10f) % 6);
            int seed = 40;
            foreach (float x in new[] { -6.2f, -1f, 5.5f, 11f })
                PropKit.ReedClump(s, new Vector3(x, RiverHeight(x), 3.1f), 8, seed++);
            Material rock = EnsureMaterial("RiverRock", new Color(0.42f, 0.42f, 0.44f));
            foreach ((float x, float size) in new[] { (-3f, 0.7f), (0.8f, 0.5f), (7.2f, 0.8f) })
                AddPrimitive(s, "Rock", PrimitiveType.Sphere, new Vector3(x, 0.08f, 3.8f), new Vector3(size, size * 0.4f, size * 0.7f), rock);
            AddPrimitive(s, "MooringPost", PrimitiveType.Cylinder, new Vector3(1.8f, RiverHeight(1.8f) + 0.5f, 3.2f), new Vector3(0.16f, 0.5f, 0.16f),
                EnsureMaterial("Driftwood", new Color(0.40f, 0.34f, 0.28f)));
            AddPrimitive(s, "Rope", PrimitiveType.Cylinder, new Vector3(1.8f, RiverHeight(1.8f) + 0.8f, 3.2f), new Vector3(0.19f, 0.04f, 0.19f),
                EnsureMaterial("Rope", new Color(0.66f, 0.58f, 0.40f)));
            PaintKit.AddLeafPile(s, "Leaves", new Vector3(-7f, RiverHeight(-7f), 2.4f), 1.6f, 2, Color.white);

            AddSpot(area, "Water", -2f, RiverHeight(-2f), "Look at the river", "Ch4_Water", 1f, 2f);
            AddCompanion(area, new Vector3(6f, RiverHeight(6f), 0.6f), "Ch4_Someone_River");
        }

        static Interactable BuildStationArea(Transform area, ChapterRig rig)
        {
            BuildStation(area, "Station_Ground", rig);
            AddBoard(area, -10f, "Read the board", "Ch4_Departures");
            AddPlatformBench(area, -5.5f, "Ch4_StationBench");
            AddSpot(area, "TrainDoor", 6.5f, 0f, "Board the train", "Ch4_Train", 1f, 2.2f);
            return AddCompanion(area, new Vector3(2.4f, 0f, 0.6f), "Ch4_Someone_Station");
        }
    }
}
