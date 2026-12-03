using System.Collections.Generic;
using System.Linq;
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
    /// Builds Chapter 5, the second cup: the hill from Chapter 1 with nobody under the maple, Wren's kitchen in the
    /// dark, the station, and the bedroom. Tea-steeping alone is the chapter's minigame. <c>&lt;&lt;lights_on&gt;&gt;</c>
    /// lights the kitchen and the house seen from the hill. Rebuilding replaces the scene file.
    /// </summary>
    public static class Chapter5SceneBuilder
    {
        const string ScenePath = Root + "/Scenes/Chapter5.unity";
        const string Chapter4ScenePath = Root + "/Scenes/Chapter4.unity";

        const float KitchenX = 1000f, StationX = 2000f, BedroomX = 3000f;

        [MenuItem("Leaving/Build/Chapter 5 Scene")]
        public static void BuildChapter5()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();
            Chapter1SceneBuilder.BuildHillLighting();

            var areas = new GameObject("Areas");
            Area hill = AddArea(areas.transform, "Hill", "The hill", 0f, -14f, 14f);
            Area kitchen = AddArea(areas.transform, "Kitchen", "Wren's kitchen", KitchenX, -9f, 9f);
            Area station = AddArea(areas.transform, "Station", "The station", StationX, -13f, 13f);
            Area bedroom = AddBedroom(areas.transform, BedroomX, "Ch5", new Color(0.30f, 0.20f, 0.30f), Keepsake.Leaf, Keepsake.Stone, Keepsake.Map);
            Area street = StreetKit.AddStreet(areas.transform, 4000f, 5, "Ch5");

            var lightWindows = new List<Renderer>();
            BuildHill(hill.transform, lightWindows);
            KitchenParts kitchenParts = BuildKitchen(kitchen.transform);
            lightWindows.AddRange(kitchenParts.Windows);

            ChapterRig rig = BuildChapterRig(input, "Chapter5", StreetKit.StartPosition(street),
                new[] { street, hill, kitchen, station, bedroom }, street, "Epilogue", "Years later");
            BuildStation(station.transform, "Station_Ground", rig);
            AddBoard(station.transform, -10f, "Wait for the train in", "Ch5_Arrivals");
            AddPlatformBench(station.transform, -5.5f, "Ch5_StationBench");
            AddSpot(station.transform, "TrainDoor", 6.5f, 0f, "Board the train", "Ch5_Train", 1f, 2.2f);

            AddTeaSteeping(rig, input, true);
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();
            AddHouseLights(rig, lightWindows, kitchenParts.Lamps, kitchenParts.Glows);

            float H(float x) => Chapter1SceneBuilder.HillHeight(x);
            AddExit(rig.Areas, hill, -10f, H(-10f), "Go down to the house", kitchen, 6f);
            AddExit(rig.Areas, hill, 12.5f, H(12.5f), "Walk to the station", station, 10.5f);
            AddExit(rig.Areas, kitchen, 7.4f, 0f, "Go back up the hill", hill, -8f);
            AddExit(rig.Areas, station, 12f, 0f, "Walk back to the hill", hill, 10.8f);
            StreetKit.Connect(rig.Areas, street, bedroom, hill, -11.2f, -13f, H(-13f), "Take the bus to the hill");

            AudioKit.AddAmbience(hill.transform, AudioKit.Wind(), 0.5f);
            AudioKit.AddAmbience(kitchen.transform, AudioKit.Kitchen(), 0.45f);
            AudioKit.AddAmbience(station.transform, AudioKit.Station(), 0.5f);
            AudioKit.AddAmbience(bedroom.transform, AudioKit.Room(), 0.4f);
            AudioKit.AddMusic(rig, AudioKit.MusicAlone(), 0.3f);

            AddEstablishingShot(new Vector3(4004f, 5f, -22f), new Vector3(6f, 0f, 0f), rig.Player.Movement);

            EdgeKit.MarkEdges();
            MoodKit.Apply(MoodKit.Grief);
            CharacterKit.TintCharacters(new Color(1f, 0.88f, 0.84f));
            FinishScene(scene, ScenePath);
            AddToBuildSettingsAfter(ScenePath, Chapter4ScenePath);
        }

        // ---------------------------------------------------------------- areas

        /// <param name="snowy">The epilogue's hill: white ground, a bare maple, and none of Chapter 5's own interactables.</param>
        internal static void BuildHill(Transform area, List<Renderer> lightWindows, bool snowy = false)
        {
            Chapter1SceneBuilder.BuildEnvironment(area);
            float H(float x) => Chapter1SceneBuilder.HillHeight(x);

            // The maple has lost its big left limb. It lies in the grass where it came down.
            Transform maple = area.Find("Environment/MapleTree");
            Transform limb = maple.Find("Canopy2");
            Object.DestroyImmediate(limb.gameObject);
            Object.DestroyImmediate(maple.Find("BranchLeft").gameObject);
            Material bark = EnsureMaterial("Bark", new Color(0.33f, 0.22f, 0.16f), EnsureTexture("Bark", 256, 256, PaintBark), 2f);
            GameObject branch = AddPrimitive(area, "FallenLimb", PrimitiveType.Cylinder, new Vector3(1.4f, H(1.4f) + 0.25f, 2.4f), new Vector3(0.35f, 2.2f, 0.35f), bark);
            branch.transform.localRotation = Quaternion.Euler(0f, 18f, 84f);
            // The fallen limb's leaves, heaped where it came down, browner now.
            if (!snowy)
                PaintKit.AddLeafPile(area, "FallenLeaves", new Vector3(-0.4f, H(-0.4f), 2.6f), 3f, 1, new Color(0.82f, 0.72f, 0.62f));
            AddPrimitive(area, "Wound", PrimitiveType.Sphere, new Vector3(-0.22f, 4.1f, -0.36f) + maple.localPosition, new Vector3(0.26f, 0.2f, 0.04f),
                EnsureMaterial("Heartwood", new Color(0.86f, 0.76f, 0.56f)));

            // The house in the valley starts dark; <<lights_on>> lights it.
            Transform house = area.Find("Environment/Backdrop/House");
            foreach (string window in new[] { "WindowLeft", "WindowRight" })
            {
                var renderer = house.Find(window).GetComponent<Renderer>();
                renderer.sharedMaterial = DarkWindow();
                lightWindows.Add(renderer);
            }

            if (snowy)
            {
                // Winter: every leaf gone from the maple and its foot, and the grass under snow.
                foreach (Transform child in maple.Cast<Transform>().ToList())
                    if (child.name.StartsWith("Canopy") || child.name.StartsWith("FallenLeaves"))
                        Object.DestroyImmediate(child.gameObject);
                var ground = area.Find("Environment/Hill").GetComponent<MeshRenderer>();
                Material[] materials = ground.sharedMaterials;
                materials[0] = EnsureMaterial("SnowGround", new Color(0.93f, 0.95f, 0.99f));
                ground.sharedMaterials = materials;
                WinterBackdrop(area.Find("Environment/Backdrop"));
                return;
            }

            var spots = new GameObject("Interactables");
            spots.transform.SetParent(area, false);
            Transform s = spots.transform;
            GameObject bench = AddSpot(s, "Bench", 8.6f, H(8.6f), "Sit", "Ch5_Bench", 1f, 1.5f);
            AddBench(bench.transform);
            AddSpot(s, "Initials", -1.5f, H(-1.5f), "Look at the stone", "Ch5_Initials", 1f, 1.2f);
            AddSpot(s, "Limb", 0.8f, H(0.8f), "Look", "Ch5_Limb", 0.6f, 1.4f);
            AddSpot(s, "Waiting", Chapter1SceneBuilder.TreeX - 2.2f, H(Chapter1SceneBuilder.TreeX - 2.2f), "Wait", "Ch5_Wait", 0.8f, 2.2f);
            AddSpot(s, "Maple", Chapter1SceneBuilder.TreeX, H(Chapter1SceneBuilder.TreeX), "Look", "Ch5_Maple", 0.8f, 2.4f);
            AddSpot(s, "HouseView", -5.5f, H(-5.5f), "Look at the house", "Ch5_HouseView", 1.2f, 2.1f);
        }

        static readonly Color SnowGrey = new Color(0.86f, 0.89f, 0.95f);

        /// <summary>
        /// Takes the autumn out of the view from the hill: the valley, river, hills and forest go white-grey and the
        /// painted trees and bushes are snow-tinted. The sun and its glow are dropped. The house keeps its colours.
        /// Works on what the shared builder made, so Chapter 1 and Chapter 5 are untouched.
        /// </summary>
        static void WinterBackdrop(Transform backdrop)
        {
            Transform house = backdrop.Find("House");
            foreach (var renderer in backdrop.GetComponentsInChildren<Renderer>(true))
            {
                if (house != null && renderer.transform.IsChildOf(house))
                    continue;
                if (renderer is SpriteRenderer sprite)
                {
                    if (sprite.name == "Sun" || sprite.name == "SunGlow")
                    {
                        sprite.gameObject.SetActive(false);
                        continue;
                    }
                    Color tint = Color.Lerp(sprite.color, SnowGrey, 0.8f);
                    tint.a = sprite.color.a;
                    sprite.color = tint;
                    continue;
                }
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material original = materials[i];
                    if (original == null)
                        continue;
                    Color snowy = Color.Lerp(original.HasProperty("_BaseColor") || original.HasProperty("_Color") ? PaintKit.BaseColour(original) : Color.white, SnowGrey, 0.8f);
                    // The river is a little darker than the snow around it.
                    if (renderer.name == "River")
                        snowy = Color.Lerp(snowy, new Color(0.62f, 0.68f, 0.78f), 0.6f);
                    materials[i] = EnsureMaterial("Winter_" + original.name, snowy);
                }
                renderer.sharedMaterials = materials;
            }
        }

        static KitchenParts BuildKitchen(Transform area)
        {
            KitchenParts parts = ValleyKit.BuildKitchen(area, new Color(0.86f, 0.52f, 0.40f), false);
            AddSpot(area, "KitchenWindow", -6.2f, 0f, "Look out", "Ch5_KitchenWindow", 0.8f, 2.4f);
            AddSpot(area, "SecondCup", -1f, 0f, "Look", "Ch5_SecondCup", 0.5f, 1.6f);
            AddSpot(area, "Letter", 0.4f, 0f, "Read", "Ch5_Letter", 0.5f, 1.6f);
            AddSpot(area, "Tin", 2f, 0f, "Look", "Ch5_Tin", 0.5f, 2.8f);
            AddSpot(area, "Kettle", 3.4f, 0f, "Kettle", "Ch5_Kettle", 0.6f, 1.9f);
            AddSpot(area, "Switches", 5f, 0f, "Lights", "Ch5_Switch", 0.5f, 2f);
            AddSpot(area, "DoorCard", 6f, 0f, "Read the card", "Ch5_DoorCard", 0.4f, 2.4f);
            // The letter, propped on the table where it can't be missed.
            AddPrimitive(area, "LetterProp", PrimitiveType.Cube, new Vector3(0.2f, 0.98f, 1.9f), new Vector3(0.3f, 0.22f, 0.02f),
                EnsureMaterial("Paper", new Color(0.93f, 0.90f, 0.82f))).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            // The daughter's card on the door frame, and the row of light switches by the door.
            Material paper = EnsureMaterial("Paper", new Color(0.93f, 0.90f, 0.82f));
            AddPrimitive(area, "DoorCardProp", PrimitiveType.Cube, new Vector3(6.4f, 2.0f, KitchenWallZ - 0.1f), new Vector3(0.45f, 0.6f, 0.02f), paper);
            Material plate = EnsureMaterial("SwitchPlate", new Color(0.82f, 0.78f, 0.68f));
            for (int i = 0; i < 3; i++)
                AddPrimitive(area, "SwitchPlate" + i, PrimitiveType.Cube, new Vector3(4.7f + i * 0.3f, 1.4f, KitchenWallZ - 0.1f), new Vector3(0.16f, 0.26f, 0.03f), plate);
            // The tin, brought down to the table beside the second cup.
            AddPrimitive(area, "TinOnTable", PrimitiveType.Cylinder, new Vector3(0.9f, 0.98f, 1.9f), new Vector3(0.28f, 0.13f, 0.28f),
                EnsureMaterial("TeaTin", new Color(0.24f, 0.36f, 0.30f)));
            return parts;
        }
    }
}
