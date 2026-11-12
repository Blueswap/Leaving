using Leaving.Core;
using Leaving.Minigames;
using Leaving.Minigames.TeaSteeping;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Tea-steeping's configs, its HUD, and a test scene that runs it until Chapter 4 exists. The Chapter 4 version is
    /// the default; the Chapter 5 version is named <c>tea_alone</c>.
    /// </summary>
    public static class TeaSteepingSceneBuilder
    {
        const string TestScenePath = Root + "/Scenes/Tests/TeaSteeping_Test.unity";
        internal const string AloneId = "tea_alone";

        static readonly Color Porcelain = new Color(0.95f, 0.93f, 0.89f);
        static readonly Color Leaf = new Color(0.30f, 0.38f, 0.18f);
        static readonly Color Wood = new Color(0.42f, 0.28f, 0.18f);

        [MenuItem("Leaving/Build/Tea Steeping Test Scene")]
        public static void BuildTest()
        {
            if (!TryBeginScene(out Scene scene))
                return;
            InputActionAsset input = EnsureInputAsset();

            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.30f, 0.22f, 0.20f);

            var systems = new GameObject("Chapter");
            var chapter = systems.AddComponent<ChapterState>();
            var controller = systems.AddComponent<MinigameController>();
            Canvas canvas = BuildCanvas();
            TeaSteepingMinigame minigame = BuildTeaSteeping(canvas.transform, input);
            (TeaSteepingConfig together, TeaSteepingConfig alone) = EnsureTeaConfigs();
            Set(controller, "minigame", minigame);
            Set(controller, "config", together);
            Set(controller, "chapter", chapter);
            AddNamed(controller, AloneId, minigame, alone);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var runner = systems.AddComponent<MinigameTestRunner>();
            Set(runner, "controller", controller);

            FinishScene(scene, TestScenePath);
            AddToBuildSettings(TestScenePath, false);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Both chapters' configs, ensured together so neither goes missing when one scene is rebuilt.</summary>
        internal static (TeaSteepingConfig Chapter4, TeaSteepingConfig Chapter5) EnsureTeaConfigs() =>
            (EnsureConfig("TeaSteeping_Ch4", TeaSteepingConfig.CreateChapter4),
             EnsureConfig("TeaSteeping_Ch5", TeaSteepingConfig.CreateChapter5));

        static TeaSteepingConfig EnsureConfig(string name, System.Func<TeaSteepingConfig> create)
        {
            string path = $"{Root}/Data/Minigames/{name}.asset";
            var config = AssetDatabase.LoadAssetAtPath<TeaSteepingConfig>(path);
            if (config != null)
                return config;

            config = create();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        static void AddNamed(MinigameController controller, string id, MinigameBase minigame, MinigameConfig config)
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

        /// <summary>
        /// The minigame and its HUD on a canvas: a dimmed backdrop, a table with two cups, a swatch of the colour to
        /// aim for, the good-cup counter, a hint and the verdict.
        /// </summary>
        internal static TeaSteepingMinigame BuildTeaSteeping(Transform canvas, InputActionAsset input)
        {
            const int slots = 2;
            var minigameObject = new GameObject("TeaSteeping");
            var minigame = minigameObject.AddComponent<TeaSteepingMinigame>();
            Set(minigame, "actions", input);

            var root = new GameObject("TeaSteepingHud", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            Stretch((RectTransform)root.transform);

            Sprite white = EnsureSprite("UI/White", 8, 8, 8f, (u, v) => Color.white);
            Sprite disc = EnsureSprite("UI/Disc", 128, 128, 128f, (u, v) => InCircle(u * 128f, v * 128f, 64f, 64f, 63f) ? Color.white : Color.clear);
            Image backdrop = AddImage(root.transform, "Backdrop", white, new Color(0.12f, 0.07f, 0.05f, 0.7f), Vector2.zero, Vector2.zero);
            Stretch(backdrop.rectTransform);

            // The table: a band of the same wooden desk the map lies on, warm under the lamp.
            Vector2 centre = new Vector2(0.5f, 0.5f);
            RectTransform table = AddPanel(root.transform, "Table", centre, centre, new Vector2(0f, -120f), new Vector2(1100f, 360f), Color.white);
            table.GetComponent<Image>().sprite = MapArt.Desk();
            table.GetComponent<Image>().type = Image.Type.Simple;

            var cups = new GameObject[slots];
            var teas = new Image[slots];
            var leaves = new GameObject[slots];
            for (int i = 0; i < slots; i++)
            {
                var cup = new GameObject($"Cup{i + 1}", typeof(RectTransform));
                cup.transform.SetParent(table, false);
                var cupRect = (RectTransform)cup.transform;
                cupRect.anchorMin = cupRect.anchorMax = Vector2.zero;
                cupRect.pivot = Vector2.zero;
                cupRect.anchoredPosition = new Vector2(250f + i * 400f, 60f);
                cupRect.sizeDelta = new Vector2(200f, 240f);

                // A tea glass on a saucer: the tea fills it from the bottom and shows its colour through the glass.
                AddImage(cup.transform, "Saucer", HudStyle.Saucer(), Color.white, new Vector2(-40f, -22f), new Vector2(280f, 60f));
                Image tea = AddImage(cup.transform, "Tea", white, Color.clear, new Vector2(18f, 10f), new Vector2(164f, 216f));
                tea.type = Image.Type.Filled;
                tea.fillMethod = Image.FillMethod.Vertical;
                tea.fillOrigin = (int)Image.OriginVertical.Bottom;
                tea.fillAmount = 0f;

                var leafGroup = new GameObject("Leaves", typeof(RectTransform));
                leafGroup.transform.SetParent(cup.transform, false);
                Stretch((RectTransform)leafGroup.transform);
                AddImage(leafGroup.transform, "Leaf1", disc, Leaf, new Vector2(50f, 40f), new Vector2(46f, 24f));
                AddImage(leafGroup.transform, "Leaf2", disc, Leaf, new Vector2(100f, 64f), new Vector2(40f, 20f));
                AddImage(leafGroup.transform, "Leaf3", disc, Leaf, new Vector2(76f, 96f), new Vector2(44f, 22f));
                leafGroup.SetActive(false);
                // The glass goes over the tea and the leaves, so they are seen through it.
                AddImage(cup.transform, "Body", HudStyle.TeaGlass(), Color.white, Vector2.zero, new Vector2(200f, 240f));

                cups[i] = cup;
                teas[i] = tea;
                leaves[i] = leafGroup;
            }

            // The colour to aim for, on a card above the table.
            RectTransform card = AddPanel(root.transform, "SwatchCard", centre, centre, new Vector2(0f, 200f), new Vector2(420f, 110f), PanelColor);
            Image swatch = AddImage(card, "Swatch", disc, Color.white, new Vector2(24f, 15f), new Vector2(80f, 80f));
            TMP_Text swatchLabel = AddText(card, "SwatchLabel", 30f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero,
                new Vector2(124f, 30f), new Vector2(280f, 50f), Cream);
            swatchLabel.text = "Steep to this";

            RectTransform counterBox = AddPanel(root.transform, "CounterBox", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -36f), new Vector2(400f, 76f), PanelColor);
            TMP_Text counter = AddText(counterBox, "Counter", 40f, TextAlignmentOptions.Center, centre, centre, Vector2.zero, new Vector2(380f, 60f), Cream);
            TMP_Text hint = AddText(root.transform, "Hint", 32f, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 60f), new Vector2(900f, 50f), Cream);
            TMP_Text result = AddText(root.transform, "Result", 72f, TextAlignmentOptions.Center, centre, centre,
                new Vector2(0f, 360f), new Vector2(1000f, 120f), Cream);

            // The HUD script lives on the canvas so it stays enabled while its root is hidden.
            HudStyle.Paperize(root.transform);
            var hud = canvas.gameObject.AddComponent<TeaSteepingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            SetArray(hud, "cups", cups);
            SetArray(hud, "teas", teas);
            SetArray(hud, "leaves", leaves);
            Set(hud, "swatch", swatch);
            Set(hud, "counter", counter);
            Set(hud, "hint", hint);
            Set(hud, "result", result);
            return minigame;
        }
    }
}
