using System.Collections.Generic;
using Leaving.Core;
using Leaving.Dialogue;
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

        // The hill is built at the origin because its ground mesh is placed in world space (Chapter1SceneBuilder);
        // the epilogue kitchen moves aside instead.
        const float HillX = 0f, EpilogueKitchenX = 1000f;
        // The last card: the title, then the credit for the music, smaller beneath it.
        const string EndCard = "Leaving\n\n<size=38%>Music by Maren Ashdown</size>";

        static readonly Color WinterLight = new Color(0.84f, 0.86f, 0.96f);

        // ---------------------------------------------------------------- title

        [MenuItem("Leaving/Build/Main Menu Scene")]
        public static void BuildMainMenu()
        {
            // The postcards show each chapter's opening view; render any that are missing before building.
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            MenuArt.StageCardPictures();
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
            MoodKit.Apply(MoodKit.Golden);
            CharacterKit.TintCharacters(new Color(1f, 0.93f, 0.84f));

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 40f;
            camera.farClipPlane = 2000f;
            cameraObject.transform.SetPositionAndRotation(new Vector3(treeX - 4.6f, Chapter1SceneBuilder.PlateauY + 2.2f, -10f), Quaternion.Euler(4f, 0f, 0f));
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CameraDrift>();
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
            Vector2 topLeft = new Vector2(0f, 1f), left = new Vector2(0f, 0.5f), centre = new Vector2(0.5f, 0.5f);
            AudioSource paper = MenuArt.AddPaperSound(cameraObject.transform);
            Color cream = new Color(0.99f, 0.95f, 0.87f);

            // A warm shade from the left so the words read over the sky, and leaves drifting across everything.
            Image shade = AddImage(c, "LeftShade", MenuArt.LeftShade(), Color.white, Vector2.zero, Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.raycastTarget = false;
            var leaves = new GameObject("Leaves", typeof(RectTransform));
            leaves.transform.SetParent(c, false);
            Stretch((RectTransform)leaves.transform);
            var drift = leaves.AddComponent<DriftingLeaves>();
            Set(drift, "leaf", MenuArt.MenuLeaf());

            // ---- the title screen
            var main = new GameObject("MainPanel", typeof(RectTransform));
            main.transform.SetParent(c, false);
            Stretch((RectTransform)main.transform);

            CanvasGroup titleGroup = MenuArt.Group(main.transform, "TitleGroup");
            MenuArt.Text(titleGroup.transform, "TitleShadow", "Leaving", MenuArt.Serif(), 190f, new Color(0.2f, 0.08f, 0.04f, 0.35f),
                TextAlignmentOptions.Left, topLeft, topLeft, new Vector2(126f, -96f), new Vector2(1100f, 230f));
            MenuArt.Text(titleGroup.transform, "Title", "Leaving", MenuArt.Serif(), 190f, cream,
                TextAlignmentOptions.Left, topLeft, topLeft, new Vector2(118f, -88f), new Vector2(1100f, 230f));
            MenuArt.Text(titleGroup.transform, "Subtitle", "every autumn, the same tree.", MenuArt.Hand(), 54f, MenuArt.Warm,
                TextAlignmentOptions.Left, topLeft, topLeft, new Vector2(134f, -300f), new Vector2(1000f, 80f), 1.5f);
            AddImage(titleGroup.transform, "Leaf", MenuArt.MenuLeaf(), new Color(0.88f, 0.36f, 0.16f), new Vector2(760f, 1080f - 300f - 66f), new Vector2(52f, 52f))
                .rectTransform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            var ticketGroups = new List<CanvasGroup>();
            Button Ticket(string label, string number, string detail, float y, float angle, out TMP_Text detailText)
            {
                CanvasGroup group = MenuArt.Group(main.transform, label + "Group");
                ticketGroups.Add(group);
                return MenuArt.AddTicket(group.transform, label, number, detail, left, new Vector2(108f, y), 600f, angle, paper, out detailText);
            }
            Button cont = Ticket("Continue", "01", string.Empty, 20f, -1.2f, out TMP_Text continueDetail);
            Button newGame = Ticket("New game", "02", "from the very first autumn", -122f, 0.8f, out _);
            Button chapters = Ticket("Chapters", "03", "go back to an autumn", -264f, -0.6f, out _);
            Button quit = Ticket("Quit", "04", "until next year", -406f, 1.1f, out _);
            MenuArt.Chain(new Selectable[] { cont, newGame, chapters, quit }, false);

            CanvasGroup hintGroup = MenuArt.Group(main.transform, "HintGroup");
            MenuArt.Text(hintGroup.transform, "Hint", "arrows or stick to choose  ·  E or Enter to go", MenuArt.Hand(), 32f,
                new Color(cream.r, cream.g, cream.b, 0.8f), TextAlignmentOptions.Right, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-60f, 40f), new Vector2(900f, 50f));

            var intro = main.AddComponent<MenuIntro>();
            var introGroups = new List<CanvasGroup> { titleGroup };
            introGroups.AddRange(ticketGroups);
            introGroups.Add(hintGroup);
            SetArray(intro, "groups", introGroups.ToArray());

            // ---- the chapter postcards
            var list = new GameObject("ChapterPanel", typeof(RectTransform));
            list.transform.SetParent(c, false);
            Stretch((RectTransform)list.transform);
            CanvasGroup headerGroup = MenuArt.Group(list.transform, "HeaderGroup");
            MenuArt.Text(headerGroup.transform, "Header", "Chapters", MenuArt.Serif(), 110f, cream, TextAlignmentOptions.Left, topLeft, topLeft,
                new Vector2(118f, -80f), new Vector2(1000f, 140f));
            MenuArt.Text(headerGroup.transform, "Subheader", "pick an autumn to go back to.", MenuArt.Hand(), 46f, MenuArt.Warm,
                TextAlignmentOptions.Left, topLeft, topLeft, new Vector2(128f, -214f), new Vector2(1000f, 70f), 1f);

            CanvasGroup cardGroup = MenuArt.Group(list.transform, "CardGroup");
            var chapterButtons = new List<Button>();
            var fronts = new List<GameObject>();
            var backs = new List<GameObject>();
            int count = SaveSystem.Chapters.Length;
            for (int i = 0; i < count; i++)
            {
                (string sceneName, string chapterTitle) = SaveSystem.Chapters[i];
                float t = i / (float)(count - 1) - 0.5f;
                // A loose fan: the middle cards a little higher, the outer ones tipped outwards.
                var position = new Vector2(t * 1560f, -40f - t * t * 120f);
                float angle = -t * 12f + (i % 2 == 0 ? 1.5f : -1.5f);
                chapterButtons.Add(MenuArt.AddPostcard(cardGroup.transform, chapterTitle, MenuArt.CardPicture(sceneName), position, angle, paper,
                    out GameObject front, out GameObject back));
                fronts.Add(front);
                backs.Add(back);
            }
            CanvasGroup backGroup = MenuArt.Group(list.transform, "BackGroup");
            Button backButton = MenuArt.AddTicket(backGroup.transform, "Back", "00", "to the title", new Vector2(0f, 0f), new Vector2(108f, 110f),
                420f, -1f, paper, out _);
            var listIntro = list.AddComponent<MenuIntro>();
            SetArray(listIntro, "groups", new[] { headerGroup, cardGroup, backGroup });
            Set(listIntro, "firstDelay", 0.05f);

            ScreenFader fader = BuildFader(c, true);
            var menu = canvas.gameObject.AddComponent<MainMenu>();
            Set(menu, "continueButton", cont);
            Set(menu, "newGameButton", newGame);
            Set(menu, "chaptersButton", chapters);
            Set(menu, "quitButton", quit);
            Set(menu, "mainPanel", main);
            Set(menu, "chapterPanel", list);
            SetArray(menu, "chapterButtons", chapterButtons.ToArray());
            Set(menu, "backButton", backButton);
            Set(menu, "fader", fader);
            Set(menu, "continueDetail", continueDetail);
            SetArray(menu, "cardFronts", fronts.ToArray());
            SetArray(menu, "cardBacks", backs.ToArray());

            FinishScene(scene, MenuPath);
            AddToBuildSettings(MenuPath, true);
        }

        // ---------------------------------------------------------------- the winter kitchen

        /// <summary>Wren's kitchen in winter, at night, with moving boxes. Returns what the lights switch.</summary>
        static KitchenParts BuildWinterKitchen(Transform area, bool lit)
        {
            KitchenParts parts = BuildKitchen(area, new Color(0.42f, 0.46f, 0.62f), lit, true);
            Transform room = area.Find("Room");
            // Snow on the hill in the window, and the maple bare.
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

        static ChapterRig BuildBookend(InputActionAsset input, string id, Area[] areas, Area kitchen, string nextScene, string card, string openingNode)
        {
            ChapterRig rig = BuildChapterRig(input, id, new Vector3(kitchen.transform.position.x + 4.6f, 0f, 0f), areas, kitchen, nextScene, card);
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
            BuildBookend(input, "Prologue", new[] { kitchen }, kitchen, "Chapter1", "The first autumn", "Prologue_Start");

            MoodKit.Apply(MoodKit.Winter);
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
            Area kitchen = AddArea(areas.transform, "Kitchen", "Home", EpilogueKitchenX, -9f, 9f);
            KitchenParts parts = BuildWinterKitchen(kitchen.transform, false);
            AddSpot(kitchen.transform, "Window", -6.2f, 0f, "Look out", "Epi_Window", 0.7f, 2.4f);
            AddSpot(kitchen.transform, "Chair", -4.9f, 0f, "Sit", "Epi_Chair", 0.4f, 1.6f);
            AddSpot(kitchen.transform, "Tin", 0f, 0f, "The tea tin", "Epi_Tin", 0.6f, 1.6f);
            AddSpot(kitchen.transform, "Boxes", 1.7f, 0f, "Look", "Epi_Boxes", 0.6f, 1.8f);
            AddPrimitive(kitchen.transform, "TinProp", PrimitiveType.Cylinder, new Vector3(0.1f, 1f, 1.6f), new Vector3(0.22f, 0.13f, 0.22f),
                EnsureMaterial("TeaTin", new Color(0.24f, 0.36f, 0.30f)));

            // The hill above the house, under snow, with Pip under the bare maple.
            Area hill = AddArea(areas.transform, "Hill", "The hill", HillX, -14f, 14f);
            var lightWindows = new List<Renderer>(parts.Windows);
            Chapter5SceneBuilder.BuildHill(hill.transform, lightWindows, true);
            float H(float x) => Chapter1SceneBuilder.HillHeight(x);
            float pipX = Chapter1SceneBuilder.TreeX - 1.9f;
            StreetKit.AddNeighbour(hill.transform, CharacterKit.Pip, new Vector3(pipX, H(pipX), 0.5f), true, "Epi_Pip", 0.95f);

            ChapterRig rig = BuildBookend(input, "Epilogue", new[] { kitchen, hill }, kitchen, PauseMenu.TitleScene, EndCard, "Epi_Start");
            // Long enough to read the credit under the title.
            Set(rig.Transition, "cardHold", 6f);
            BattleArt.Build(rig, BattleArt.EnsureEpilogueConfig(), "battle_pip");
            rig.Canvas.transform.Find("ScreenFader").SetAsLastSibling();
            AddHouseLights(rig, lightWindows, parts.Lamps, parts.Glows);
            AddExit(rig.Areas, kitchen, 7.4f, 0f, "Go up the hill", hill, -8f);
            AddExit(rig.Areas, hill, -10f, H(-10f), "Go down to the house", kitchen, 6f);
            AudioKit.AddAmbience(hill.transform, AudioKit.Wind(), 0.5f);

            MoodKit.Apply(MoodKit.Winter);
            CharacterKit.TintCharacters(WinterLight);
            FinishScene(scene, EpiloguePath);
            AddToBuildSettingsAfter(EpiloguePath, Root + "/Scenes/Chapter5.unity");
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
