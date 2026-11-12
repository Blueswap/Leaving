using System.Collections.Generic;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames.MapTracing;
using Leaving.UI;
using Leaving.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;
using static Leaving.EditorTools.ValleyKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The scenes around the five autumns: the title screen, the prologue and the epilogue. The prologue and
    /// epilogue are the same winter kitchen, Wren's, years later; the player only learns that in Chapter 4.
    /// Rebuilding replaces the scene files.
    /// </summary>
    public static class BookendSceneBuilder
    {
        const string MenuPath = Root + "/Scenes/MainMenu.unity";
        const string ProloguePath = Root + "/Scenes/Prologue.unity";
        const string EpiloguePath = Root + "/Scenes/Epilogue.unity";

        static readonly Color WinterLight = new Color(0.84f, 0.86f, 0.96f);

        // ---------------------------------------------------------------- title

        [MenuItem("Leaving/Build/Main Menu Scene")]
        public static void BuildMainMenu()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            Chapter1SceneBuilder.BuildHillLighting();
            Chapter1SceneBuilder.BuildEnvironment(null);
            float H(float x) => Chapter1SceneBuilder.HillHeight(x);

            // The two of them under the maple, at the hour the game is set.
            const float treeX = Chapter1SceneBuilder.TreeX;
            var hare = new GameObject("Hare");
            hare.transform.position = new Vector3(treeX - 3f, H(treeX - 3f), 0.6f);
            CharacterKit.BuildHare(hare.transform);
            var deer = new GameObject("Someone");
            deer.transform.position = new Vector3(treeX - 1.6f, H(treeX - 1.6f), 0.6f);
            CharacterKit.BuildDeer(deer.transform).Root.localScale = new Vector3(-1f, 1f, 1f);
            CharacterKit.TintCharacters(new Color(1f, 0.93f, 0.84f));

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 40f;
            camera.farClipPlane = 2000f;
            cameraObject.transform.SetPositionAndRotation(new Vector3(treeX - 4.6f, Chapter1SceneBuilder.PlateauY + 2.2f, -10f), Quaternion.Euler(4f, 0f, 0f));
            cameraObject.AddComponent<AudioListener>();
            var music = cameraObject.AddComponent<AudioSource>();
            music.clip = AudioKit.MusicHill();
            music.loop = true;
            music.volume = 0.35f;
            var wind = new GameObject("Wind").AddComponent<AudioSource>();
            wind.clip = AudioKit.Wind();
            wind.loop = true;
            wind.volume = 0.35f;

            Canvas canvas = BuildCanvas();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Transform c = canvas.transform;
            Vector2 left = new Vector2(0f, 0.5f), centre = new Vector2(0.5f, 0.5f);

            TMP_Text title = AddText(c, "Title", 150f, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(110f, -90f), new Vector2(1000f, 180f), Cream);
            title.text = "Leaving";
            title.fontStyle = FontStyles.Bold;
            TMP_Text subtitle = AddText(c, "Subtitle", 38f, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(116f, -260f), new Vector2(1000f, 60f), new Color(Cream.r, Cream.g, Cream.b, 0.85f));
            subtitle.text = "Every autumn, the same tree.";

            var main = new GameObject("MainPanel", typeof(RectTransform));
            main.transform.SetParent(c, false);
            Stretch((RectTransform)main.transform);
            Button cont = MenuKit.AddButton(main.transform, "Continue", left, new Vector2(110f, 40f), new Vector2(420f, 72f));
            Button newGame = MenuKit.AddButton(main.transform, "New game", left, new Vector2(110f, -50f), new Vector2(420f, 72f));
            Button chapters = MenuKit.AddButton(main.transform, "Chapters", left, new Vector2(110f, -140f), new Vector2(420f, 72f));
            Button quit = MenuKit.AddButton(main.transform, "Quit", left, new Vector2(110f, -230f), new Vector2(420f, 72f));
            MenuKit.ChainVertically(cont, newGame, chapters, quit);

            var list = new GameObject("ChapterPanel", typeof(RectTransform));
            list.transform.SetParent(c, false);
            Stretch((RectTransform)list.transform);
            var chapterButtons = new List<Button>();
            for (int i = 0; i < SaveSystem.Chapters.Length; i++)
                chapterButtons.Add(MenuKit.AddButton(list.transform, SaveSystem.Chapters[i].Title, left,
                    new Vector2(110f, 130f - i * 70f), new Vector2(620f, 60f), 32f));
            Button back = MenuKit.AddButton(list.transform, "Back", left, new Vector2(110f, 130f - SaveSystem.Chapters.Length * 70f - 16f), new Vector2(620f, 60f), 32f);
            var all = new List<Button>(chapterButtons) { back };
            MenuKit.ChainVertically(all.ToArray());

            ScreenFader fader = BuildFader(c, true);
            var menu = canvas.gameObject.AddComponent<MainMenu>();
            Set(menu, "continueButton", cont);
            Set(menu, "newGameButton", newGame);
            Set(menu, "chaptersButton", chapters);
            Set(menu, "quitButton", quit);
            Set(menu, "mainPanel", main);
            Set(menu, "chapterPanel", list);
            SetArray(menu, "chapterButtons", chapterButtons.ToArray());
            Set(menu, "backButton", back);
            Set(menu, "fader", fader);

            FinishScene(scene, MenuPath);
            AddToBuildSettings(MenuPath, true);
        }

        // ---------------------------------------------------------------- the winter kitchen

        /// <summary>Wren's kitchen in winter, at night, with moving boxes. Returns what the lights switch.</summary>
        static KitchenParts BuildWinterKitchen(Transform area, bool lit)
        {
            KitchenParts parts = BuildKitchen(area, new Color(0.42f, 0.46f, 0.62f), lit);
            Transform room = area.Find("Room");
            // Snow on the hill in the window, and the maple bare.
            AddPrimitive(room, "ViewSnow", PrimitiveType.Sphere, new Vector3(-6f, 1.94f, KitchenWallZ - 0.095f), new Vector3(1.96f, 0.74f, 0.01f),
                EnsureUnlitMaterial("Snow", new Color(0.88f, 0.90f, 0.96f)));
            AddPrimitive(room, "ViewBareTree", PrimitiveType.Sphere, new Vector3(-5.85f, 2.42f, KitchenWallZ - 0.11f), new Vector3(0.36f, 0.28f, 0.01f),
                EnsureUnlitMaterial("BareTree", new Color(0.18f, 0.15f, 0.16f)));
            for (int i = 0; i < 14; i++)
                AddPrimitive(room, "Flake", PrimitiveType.Sphere, new Vector3(-6.9f + (i * 0.37f) % 1.9f, 1.7f + (i * 0.53f) % 1.4f, KitchenWallZ - 0.12f),
                    Vector3.one * 0.035f, EnsureUnlitMaterial("Snow", new Color(0.88f, 0.90f, 0.96f)));

            // Moving boxes, taped, some open.
            Material cardboard = EnsureMaterial("Cardboard", new Color(0.66f, 0.50f, 0.32f));
            Material tape = EnsureMaterial("Tape", new Color(0.80f, 0.70f, 0.48f));
            var boxes = new[] { new Vector4(1.2f, 0f, 1.1f, 0.6f), new Vector4(1.9f, 0f, 1.3f, 0.5f), new Vector4(1.5f, 0.6f, 1.2f, 0.45f), new Vector4(-2.4f, 0f, 1.4f, 0.55f) };
            foreach (Vector4 b in boxes)
            {
                AddPrimitive(room, "Box", PrimitiveType.Cube, new Vector3(b.x, b.y + b.w * 0.5f, b.z), new Vector3(b.w * 1.3f, b.w, b.w), cardboard);
                AddPrimitive(room, "Tape", PrimitiveType.Cube, new Vector3(b.x, b.y + b.w * 0.5f, b.z - b.w * 0.5f - 0.005f), new Vector3(0.08f, b.w, 0.01f), tape);
            }
            return parts;
        }

        static ChapterRig BuildBookend(InputActionAsset input, string id, Area kitchen, string nextScene, string card, string openingNode)
        {
            ChapterRig rig = BuildChapterRig(input, id, new Vector3(4.6f, 0f, 0f), new[] { kitchen }, kitchen, nextScene, card);
            var opening = rig.Chapter.gameObject.AddComponent<OpeningDialogue>();
            Set(opening, "bridge", rig.Bridge);
            Set(opening, "node", openingNode);
            AudioKit.AddAmbience(kitchen.transform, AudioKit.Room(), 0.45f);
            AudioKit.AddMusic(rig, AudioKit.MusicMemory(), 0.25f);
            return rig;
        }

        [MenuItem("Leaving/Build/Prologue Scene")]
        public static void BuildPrologue()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();
            BuildLighting(EnsureSkyMaterial("SkyDusk", PaintSkyDusk), new Color(0.40f, 0.42f, 0.52f), new Color(0.7f, 0.75f, 0.95f), 0.6f, new Vector3(30f, 150f, 0f));

            var areas = new GameObject("Areas");
            Area kitchen = AddArea(areas.transform, "Kitchen", "A kitchen", 0f, -9f, 9f);
            BuildWinterKitchen(kitchen.transform, true);
            BuildBookend(input, "Prologue", kitchen, "Chapter1", "The first autumn", "Prologue_Start");

            CharacterKit.TintCharacters(WinterLight);
            FinishScene(scene, ProloguePath);
            AddToBuildSettingsAfter(ProloguePath, MenuPath);
        }

        [MenuItem("Leaving/Build/Epilogue Scene")]
        public static void BuildEpilogue()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();
            BuildLighting(EnsureSkyMaterial("SkyDusk", PaintSkyDusk), new Color(0.40f, 0.42f, 0.52f), new Color(0.7f, 0.75f, 0.95f), 0.6f, new Vector3(30f, 150f, 0f));

            var areas = new GameObject("Areas");
            Area kitchen = AddArea(areas.transform, "Kitchen", "Home", 0f, -9f, 9f);
            KitchenParts parts = BuildWinterKitchen(kitchen.transform, false);
            AddSpot(kitchen.transform, "Window", -6.2f, 0f, "Look out", "Epi_Window", 0.7f, 2.4f);
            AddSpot(kitchen.transform, "Chair", -4.9f, 0f, "Sit", "Epi_Chair", 0.4f, 1.6f);
            AddSpot(kitchen.transform, "Tin", 0f, 0f, "The tea tin", "Epi_Tin", 0.6f, 1.6f);
            AddSpot(kitchen.transform, "Boxes", 1.7f, 0f, "Look", "Epi_Boxes", 0.6f, 1.8f);
            AddPrimitive(kitchen.transform, "TinProp", PrimitiveType.Cylinder, new Vector3(0.1f, 1f, 1.6f), new Vector3(0.22f, 0.13f, 0.22f),
                EnsureMaterial("TeaTin", new Color(0.24f, 0.36f, 0.30f)));

            ChapterRig rig = BuildBookend(input, "Epilogue", kitchen, PauseMenu.TitleScene, "Leaving", "Epi_Start");
            MapTracingConfig config = EnsureEpilogueMapConfig();
            MapTracingMinigame map = BuildMapTracing(rig, input, config);
            Set(rig.Controller, "minigame", map);
            Set(rig.Controller, "config", config);
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();
            AddHouseLights(rig, parts.Windows, parts.Lamps, parts.Glows);

            CharacterKit.TintCharacters(WinterLight);
            FinishScene(scene, EpiloguePath);
            AddToBuildSettingsAfter(EpiloguePath, Root + "/Scenes/Chapter5.unity");
        }

        static MapTracingConfig EnsureEpilogueMapConfig()
        {
            string path = $"{Root}/Data/Minigames/MapTracing_Epilogue.asset";
            var config = AssetDatabase.LoadAssetAtPath<MapTracingConfig>(path);
            if (config != null)
                return config;
            config = MapTracingConfig.CreateEpilogue();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>Every scene in the game, in play order.</summary>
        [MenuItem("Leaving/Build/All Scenes")]
        public static void BuildAll()
        {
            BuildMainMenu();
            BuildPrologue();
            CharacterKit.BuildAllChapters();
            BuildEpilogue();
            OrderBuildSettings();
        }

        /// <summary>Puts the title first and the game's scenes in play order, ahead of anything else in the list.</summary>
        [MenuItem("Leaving/Build/Order Build Settings")]
        public static void OrderBuildSettings()
        {
            var order = new List<string> { MenuPath };
            foreach ((string sceneName, string _) in SaveSystem.Chapters)
                order.Add($"{Root}/Scenes/{sceneName}.unity");
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in order)
                if (System.IO.File.Exists(path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
                if (!order.Contains(existing.path))
                    scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
