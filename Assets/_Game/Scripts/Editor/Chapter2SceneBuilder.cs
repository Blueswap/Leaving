using Leaving.Minigames.StoneSkipping;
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
    /// Builds the greybox Chapter 2 scene: the path down from the hill, the river bank, the old bridge, and the bedroom at home.
    /// Rebuilding replaces the scene file.
    /// </summary>
    public static class Chapter2SceneBuilder
    {
        const string ScenePath = Root + "/Scenes/Chapter2.unity";
        const string Chapter1ScenePath = Root + "/Scenes/Chapter1.unity";

        // Area origins, far enough apart that nothing overlaps while editing.
        const float BankX = 1000f, BridgeX = 2000f, BedroomX = 3000f;
        // Where the ground stops and the water starts, behind the walking plane.
        const float ShoreZ = 3.5f;
        const float WaterY = -0.05f;

        [MenuItem("Leaving/Build/Chapter 2 Scene")]
        public static void BuildChapter2()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();

            // The same sunset sky as Chapter 1, a little earlier in the day: the sun is higher and softer.
            BuildLighting(EnsureSkyMaterial("Sky", PaintSky), new Color(0.80f, 0.70f, 0.60f),
                new Color(1f, 0.82f, 0.58f), 1.4f, new Vector3(28f, 200f, 0f));

            var areas = new GameObject("Areas");
            Area path = AddArea(areas.transform, "Path", "The path", 0f, -12f, 12f);
            Area bank = AddArea(areas.transform, "RiverBank", "The river bank", BankX, -13f, 13f);
            Area bridge = AddArea(areas.transform, "OldBridge", "The old bridge", BridgeX, -13f, 10f);
            Area bedroom = AddBedroom(areas.transform, BedroomX, "Ch2", new Color(0.20f, 0.28f, 0.48f), Keepsake.Leaf);
            Area street = StreetKit.AddStreet(areas.transform, 4000f, 2, "Ch2");

            BuildPath(path.transform);
            Interactable someone = BuildRiverBank(bank.transform);
            BuildOldBridge(bridge.transform);

            ChapterRig rig = BuildChapterRig(input, "Chapter2", StreetKit.StartPosition(street),
                new[] { street, path, bank, bridge, bedroom }, street, "Chapter3", string.Empty);

            AddExit(rig.Areas, path, 11.5f, PathHeight(11.5f), "Go down to the river", bank, -11f);
            AddExit(rig.Areas, bank, -12.5f, BankHeight(-12.5f), "Go back up the path", path, 10f);
            AddExit(rig.Areas, bank, 12.5f, BankHeight(12.5f), "Walk downstream", bridge, -11f);
            AddExit(rig.Areas, bridge, -12.5f, BridgeHeight(-12.5f), "Walk upstream", bank, 11f);
            // Home is back up the path, the way the player came.
            StreetKit.Connect(rig.Areas, street, bedroom, path, -10f, -11.5f, PathHeight(-11.5f), "Take the bus to the river path");

            AddEstablishingShot(new Vector3(4004f, 5f, -22f), new Vector3(6f, 0f, 0f), rig.Player.Movement);
            AddDialogueCamera(new Vector3(BankX + 5f, BankHeight(6f) + 1.1f, -5.2f), someone, rig.Bridge, rig.Controller);

            AudioKit.AddAmbience(path.transform, AudioKit.Wind(), 0.4f);
            AudioKit.AddAmbience(bank.transform, AudioKit.River(), 0.5f);
            AudioKit.AddAmbience(bridge.transform, AudioKit.River(), 0.4f);
            AudioKit.AddAmbience(bedroom.transform, AudioKit.Room(), 0.4f);
            AudioKit.AddMusic(rig, AudioKit.MusicRiver(), 0.3f);

            // Stone-skipping on its own side-on stretch of river, shown only while it runs.
            const float throwLocalX = 4.6f;
            StoneSkippingConfig stoneConfig = EnsureStoneConfig();
            StoneSkippingMinigame stones = BuildStoneSkipping(bank.transform, BankX + throwLocalX, stoneConfig, rig, input);
            Set(rig.Controller, "minigame", stones);
            Set(rig.Controller, "config", stoneConfig);
            // Stepped from Yarn by name, the way Chapter 4's river is: the same minigame and config as the default.
            ValleyKit.AddNamed(rig.Controller, "stones", stones, stoneConfig);
            BuildStoneHud(rig.Canvas.transform, stones);
            // The fader was added before the HUD; it must stay on top of it.
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();

            EdgeKit.MarkEdges();
            MoodKit.Apply(MoodKit.Golden);
            CharacterKit.TintCharacters(new Color(1f, 0.95f, 0.88f));
            FinishScene(scene, ScenePath);
            AddToBuildSettingsAfter(ScenePath, Chapter1ScenePath);
        }

        // ---------------------------------------------------------------- ground profiles (x relative to the area)

        // The path comes down from the left.
        static float PathHeight(float x) =>
            Mathf.Lerp(2.5f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-14f, 10f, x)));

        // A grass bank on the left, sloping to a pebble shore.
        static float BankHeight(float x) =>
            Mathf.Lerp(1f, 0.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-6f, 2f, x)));

        // Low shore, rising to the bridge approach on the right.
        static float BridgeHeight(float x) =>
            0.3f + 0.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 9f, x));

        // ---------------------------------------------------------------- areas

        static void BuildPath(Transform area)
        {
            Material grass = EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            AddGround(area, "Ch2_Path_Ground", -34f, 34f, 90f, PathHeight, grass, earth);

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);

            // A worn strip of bare earth along the walking plane.
            for (int i = -6; i <= 6; i++)
            {
                float x = i * 2.6f;
                AddPrimitive(scenery.transform, "PathPatch", PrimitiveType.Sphere, new Vector3(x, PathHeight(x) + 0.01f, 0.4f), new Vector3(2.9f, 0.04f, 1.3f), earth);
            }

            ScatterTrees(scenery.transform, 21, 46, new Rect(-34f, 7f, 68f, 70f), PathHeight, AutumnFoliage());

            // The hill from Chapter 1, above and behind, with its maple on top.
            Material hill = EnsureMaterial("DistantHillNear", new Color(0.50f, 0.36f, 0.34f));
            AddPrimitive(scenery.transform, "OldHill", PrimitiveType.Sphere, new Vector3(-70f, 0f, 190f), new Vector3(260f, 110f, 140f), hill);
            AddPrimitive(scenery.transform, "OldHillTrunk", PrimitiveType.Cylinder, new Vector3(-70f, 59f, 180f), new Vector3(1.6f, 5f, 1.6f),
                EnsureMaterial("Bark", new Color(0.33f, 0.22f, 0.16f), EnsureTexture("Bark", 256, 256, PaintBark), 2f));
            AddPrimitive(scenery.transform, "OldHillMaple", PrimitiveType.Sphere, new Vector3(-70f, 68f, 180f), new Vector3(15f, 10f, 13f),
                EnsureMaterial("MapleRed", new Color(0.80f, 0.27f, 0.14f)));
            AddDistantHills(scenery.transform, EnsureMaterial("DistantHillFar", new Color(0.62f, 0.46f, 0.46f)), hill);

            GameObject signpost = AddSpot(area, "Signpost", 3f, PathHeight(3f), "Read", "Ch2_Signpost", 1f, 2.4f);
            AddPrimitive(signpost.transform, "Post", PrimitiveType.Cylinder, new Vector3(0f, 1f, 1.2f), new Vector3(0.12f, 1f, 0.12f), wood);
            AddPrimitive(signpost.transform, "Board", PrimitiveType.Cube, new Vector3(0.35f, 1.7f, 1.2f), new Vector3(1.1f, 0.3f, 0.06f), wood);

            GameObject fence = AddSpot(area, "Fence", -3f, PathHeight(-3f), "Look", "Ch2_Fence", 1.2f, 1.8f);
            AddPrimitive(fence.transform, "PostLeft", PrimitiveType.Cube, new Vector3(-1.2f, 0.5f, 1.6f), new Vector3(0.14f, 1.1f, 0.14f), wood);
            AddPrimitive(fence.transform, "PostRight", PrimitiveType.Cube, new Vector3(1.2f, 0.45f, 1.6f), new Vector3(0.14f, 1.1f, 0.14f), wood);
            AddPrimitive(fence.transform, "RailTop", PrimitiveType.Cube, new Vector3(0f, 0.85f, 1.6f), new Vector3(2.5f, 0.1f, 0.08f), wood);
            // The lower rail has come loose at one end.
            GameObject rail = AddPrimitive(fence.transform, "RailBroken", PrimitiveType.Cube, new Vector3(-0.3f, 0.3f, 1.6f), new Vector3(1.9f, 0.1f, 0.08f), wood);
            rail.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);

            // Nothing stands here; the prompt is the marker.
            AddSpot(area, "HillView", -8f, PathHeight(-8f), "Look back at the hill", "Ch2_HillView", 1.2f, 2.1f);
        }

        static Interactable BuildRiverBank(Transform area)
        {
            Material grass = EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            Material stone = EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f));
            AddGround(area, "Ch2_Bank_Ground", -35f, 35f, ShoreZ, BankHeight, grass, earth);

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            AddRiver(scenery.transform, 115f, 30);
            AddFarFields(scenery.transform, 115f, 41);

            // Pebbles where the grass gives way to the shore.
            var random = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Lerp(1f, 14f, (float)random.NextDouble());
                float z = Mathf.Lerp(-1.2f, 3.2f, (float)random.NextDouble());
                float size = Mathf.Lerp(0.15f, 0.4f, (float)random.NextDouble());
                AddPrimitive(scenery.transform, "Pebble", PrimitiveType.Sphere, new Vector3(x, BankHeight(x) + 0.02f, z), new Vector3(size, size * 0.4f, size * 0.8f), stone);
            }

            GameObject willow = AddSpot(area, "Willow", -9f, BankHeight(-9f), "Look", "Ch2_Willow", 1.2f, 2.6f);
            Material willowLeaves = EnsureMaterial("WillowGreen", new Color(0.58f, 0.60f, 0.30f));
            // A painted trunk, like the maple's, between the back curtain and the crown. (A solid cylinder here put its
            // front face at the crown's own depth and pushed through the leaves.)
            PaintKit.AddTrunk(willow.transform, "Trunk", new Vector3(0f, -0.1f, 2.3f), 1.7f, 4.6f, new Color(0.42f, 0.31f, 0.24f));
            // Painted like the maple: a crown, and long hanging curtains of leaves, darker behind.
            Color green = PaintKit.BaseColour(willowLeaves);
            PaintKit.AddCanopy(willow.transform, "DroopBack", new Vector3(0.3f, 3.2f, 2.6f), 2.6f, 4.4f, green * 0.8f, 2);
            PaintKit.AddCanopy(willow.transform, "Crown", new Vector3(0f, 4.7f, 1.9f), 6.2f, 3.6f, green, 1);
            PaintKit.AddCanopy(willow.transform, "DroopLeft", new Vector3(-2f, 3.1f, 1.8f), 2f, 4.6f, green * 0.92f, 0);
            PaintKit.AddCanopy(willow.transform, "DroopRight", new Vector3(2.1f, 3f, 1.8f), 2f, 4.8f, green * 0.92f, 2);

            GameObject boat = AddSpot(area, "Boat", -3f, BankHeight(-3f), "Look", "Ch2_Boat", 1.2f, 1.6f);
            Material boatWood = EnsureMaterial("BoatWood", new Color(0.36f, 0.42f, 0.44f));
            // Upturned: a flattened hull with a keel along the top.
            AddPrimitive(boat.transform, "Hull", PrimitiveType.Sphere, new Vector3(0f, 0.3f, 1.7f), new Vector3(2.8f, 0.9f, 1.2f), boatWood);
            AddPrimitive(boat.transform, "Keel", PrimitiveType.Cube, new Vector3(0f, 0.74f, 1.7f), new Vector3(2.2f, 0.06f, 0.08f), boatWood);

            GameObject stones = AddSpot(area, "FlatStones", 3.5f, BankHeight(3.5f), "Pick up a stone", "Ch2_Stones", 1f, 1.3f);
            AddPrimitive(stones.transform, "Stone1", PrimitiveType.Sphere, new Vector3(0f, 0.06f, 1f), new Vector3(0.55f, 0.1f, 0.45f), stone);
            AddPrimitive(stones.transform, "Stone2", PrimitiveType.Sphere, new Vector3(0.3f, 0.14f, 1.05f), new Vector3(0.45f, 0.09f, 0.4f), stone);
            AddPrimitive(stones.transform, "Stone3", PrimitiveType.Sphere, new Vector3(-0.35f, 0.05f, 0.8f), new Vector3(0.4f, 0.08f, 0.35f), stone);
            AddPrimitive(stones.transform, "Stone4", PrimitiveType.Sphere, new Vector3(0.1f, 0.21f, 1f), new Vector3(0.38f, 0.08f, 0.33f), stone);

            GameObject reeds = AddSpot(area, "Reeds", 9.5f, BankHeight(9.5f), "Look", "Ch2_Reeds", 1.1f, 2f);
            // Three clumps: stems leaning every way, bulrushes on the tallest, grass at the foot.
            PropKit.ReedClump(reeds.transform, new Vector3(-0.8f, 0f, 2.9f), 9, 21);
            PropKit.ReedClump(reeds.transform, new Vector3(0.2f, 0f, 3.3f), 11, 22);
            PropKit.ReedClump(reeds.transform, new Vector3(1.1f, 0f, 2.7f), 7, 23);

            // Someone stands at the water's edge.
            return AddCompanion(area, new Vector3(6f, BankHeight(6f), 0.6f), "Ch2_Someone");
        }

        static void BuildOldBridge(Transform area)
        {
            Material grass = EnsureMaterial("Grass", new Color(0.55f, 0.58f, 0.30f), EnsureTexture("Grass", 512, 512, PaintGrass));
            Material earth = EnsureMaterial("Earth", new Color(0.36f, 0.26f, 0.19f), EnsureTexture("Earth", 512, 512, PaintEarth));
            Material stone = EnsureMaterial("BridgeStone", new Color(0.62f, 0.58f, 0.52f));
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            AddGround(area, "Ch2_Bridge_Ground", -35f, 32f, ShoreZ, BridgeHeight, grass, earth);

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(area, false);
            // The river is narrower here, so the far bank and its house are close.
            const float farBankZ = 45f;
            AddRiver(scenery.transform, farBankZ, 14);

            AddHouse(scenery.transform, "House", new Vector3(-2f, 2f, farBankZ + 14f), new Vector3(22f, 11f, 15f),
                EnsureMaterial("HouseWall", new Color(0.88f, 0.80f, 0.66f)),
                EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f)),
                EnsureUnlitMaterial("WindowGlow", new Color(1f, 0.84f, 0.45f)));
            AddFarFields(scenery.transform, farBankZ, 42);

            GameObject jetty = AddSpot(area, "Jetty", -6f, BridgeHeight(-6f), "Look", "Ch2_Jetty", 1.2f, 1.8f);
            // Separate boards with gaps between, some newer than the rest.
            PropKit.Jetty(jetty.transform, new Vector3(0f, 0.15f, 3.2f), 1.7f, 6.4f, wood);
            for (int i = 0; i < 3; i++)
            {
                float z = 4.4f + i * 2.4f;
                AddPrimitive(jetty.transform, "PostLeft", PrimitiveType.Cylinder, new Vector3(-0.8f, -0.2f, z), new Vector3(0.14f, 0.6f, 0.14f), wood);
                AddPrimitive(jetty.transform, "PostRight", PrimitiveType.Cylinder, new Vector3(0.8f, -0.2f, z), new Vector3(0.14f, 0.6f, 0.14f), wood);
            }

            // The bridge crosses away from the camera, on the right.
            GameObject bridge = AddSpot(area, "Bridge", 8.5f, BridgeHeight(8.5f), "Look at the bridge", "Ch2_Bridge", 1.2f, 2.4f);
            float deckLength = farBankZ - ShoreZ + 4f;
            float deckCentreZ = ShoreZ + deckLength * 0.5f - 2f;
            AddPrimitive(bridge.transform, "Deck", PrimitiveType.Cube, new Vector3(3.5f, 1.3f, deckCentreZ), new Vector3(4.4f, 0.6f, deckLength), stone);
            AddPrimitive(bridge.transform, "WallNear", PrimitiveType.Cube, new Vector3(1.5f, 1.95f, deckCentreZ), new Vector3(0.4f, 0.7f, deckLength), stone);
            AddPrimitive(bridge.transform, "WallFar", PrimitiveType.Cube, new Vector3(5.5f, 1.95f, deckCentreZ), new Vector3(0.4f, 0.7f, deckLength), stone);
            for (int i = 0; i < 3; i++)
                AddPrimitive(bridge.transform, "Pier", PrimitiveType.Cube, new Vector3(3.5f, 0f, ShoreZ + 6f + i * 14f), new Vector3(4f, 2.6f, 3f), stone);
            // Coping along the top of both parapets, and the stone kerb along the deck.
            Material coping = EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f));
            foreach (float x in new[] { 1.5f, 5.5f })
                AddPrimitive(bridge.transform, "Coping", PrimitiveType.Cube, new Vector3(x, 2.33f, deckCentreZ), new Vector3(0.52f, 0.08f, deckLength + 0.1f), coping);

            // Nothing stands here; the prompt is the marker.
            AddSpot(area, "HouseView", 0f, BridgeHeight(0f), "Look at the house", "Ch2_House", 1.2f, 2.1f);
        }

        /// <summary>
        /// Sheaves and bales on the far bank, in the same fields as the Chapter 1 valley. Added after the bank's trees
        /// and any house so the props keep clear of them.
        /// </summary>
        static void AddFarFields(Transform scenery, float farBankZ, int seed)
        {
            float centreX = scenery.position.x;
            FieldKit.ScatterFarBank(scenery, seed, new Rect(centreX - 100f, farBankZ + 4f, 200f, 56f), scenery.position.y + 2f, new Color(0.80f, 0.66f, 0.52f));
        }

        /// <summary>Water from the shore to a far bank at the given depth, the far bank with its trees, and distant hills.</summary>
        static void AddRiver(Transform scenery, float farBankZ, int treeCount)
        {
            float waterDepth = farBankZ - ShoreZ;
            AddPrimitive(scenery, "Water", PrimitiveType.Cube, new Vector3(0f, WaterY - 0.05f, ShoreZ + waterDepth * 0.5f), new Vector3(700f, 0.1f, waterDepth),
                EnsureWaterMaterial("RiverSunset", new Color(0.50f, 0.50f, 0.48f), new Color(0.98f, 0.78f, 0.60f),
                    new Color(0.52f, 0.34f, 0.22f), new Color(0.14f, 0.20f, 0.20f)));
            AddPrimitive(scenery, "FarBank", PrimitiveType.Cube, new Vector3(0f, 0f, farBankZ + 150f), new Vector3(700f, 4f, 300f),
                FieldKit.PatchworkMaterial());
            ScatterTrees(scenery, 33, treeCount, new Rect(-150f, farBankZ + 6f, 300f, 60f), _ => 2f, AutumnFoliage());
            AddDistantHills(scenery, EnsureMaterial("DistantHillFar", new Color(0.62f, 0.46f, 0.46f)),
                EnsureMaterial("DistantHillNear", new Color(0.50f, 0.36f, 0.34f)));
        }
    }
}
