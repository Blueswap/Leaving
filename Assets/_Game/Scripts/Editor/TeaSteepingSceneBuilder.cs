using System.Linq;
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
        internal const string TogetherId = "tea";
        internal const string AloneId = "tea_alone";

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
            AddNamed(controller, TogetherId, minigame, together);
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
            (EnsureConfig("TeaSteeping_Ch4", "Ch4_Tea", TeaSteepingConfig.CreateChapter4, c => c.ApplyChapter4()),
             EnsureConfig("TeaSteeping_Ch5", "Ch5_Tea", TeaSteepingConfig.CreateChapter5, c => c.ApplyChapter5()));

        static TeaSteepingConfig EnsureConfig(string name, string talkPrefix, System.Func<TeaSteepingConfig> create,
            System.Action<TeaSteepingConfig> apply)
        {
            string path = $"{Root}/Data/Minigames/{name}.asset";
            var config = AssetDatabase.LoadAssetAtPath<TeaSteepingConfig>(path);
            if (config != null)
            {
                MigrateTeaConfig(config, talkPrefix, apply);
                return config;
            }

            config = create();
            config.talkPrefix = talkPrefix;
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        /// <summary>
        /// Brings a config made before the levels up to date in place, keeping its asset and GUID: it gets its levels
        /// and the company flags when it has no levels, and the talk prefix when that is empty. Running it again changes nothing.
        /// </summary>
        internal static void MigrateTeaConfig(TeaSteepingConfig config, string talkPrefix, System.Action<TeaSteepingConfig> apply)
        {
            bool changed = false;
            if (config.levels == null || config.levels.Count == 0)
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

        static RectTransform AddHand(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 pivot)
        {
            Image image = AddImage(parent, name, sprite, Color.white, Vector2.zero, size);
            image.rectTransform.pivot = pivot;
            image.gameObject.SetActive(false);
            return image.rectTransform;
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

            // Wren's kitchen table, close up, under the lamp: the whole screen is the painting.
            Image backdrop = AddImage(root.transform, "Backdrop", TeaArt.Backdrop(), Color.white, Vector2.zero, Vector2.zero);
            Stretch(backdrop.rectTransform);
            backdrop.preserveAspect = false;

            // The pot to the left with steam curling from its spout, the tin to the right.
            // Shadows fall away from the lamp (upper left): a soft one stretched to the right, and a tight dark one
            // right where each thing meets the cloth, so nothing looks printed on it.
            AddImage(root.transform, "PotShadow", TeaArt.Shadow(), Color.white, new Vector2(215f, 160f), new Vector2(420f, 80f));
            AddImage(root.transform, "PotContact", TeaArt.ContactShadow(), Color.white, new Vector2(215f, 186f), new Vector2(270f, 34f));
            AddImage(root.transform, "Teapot", TeaArt.Teapot(), Color.white, new Vector2(170f, 180f), new Vector2(380f, 309f));
            for (int i = 0; i < 3; i++)
            {
                Image steam = AddImage(root.transform, "Steam", TeaArt.Steam(), new Color(1f, 1f, 1f, 0f), new Vector2(510f + i * 6f, 384f), new Vector2(56f, 140f));
                var wisp = steam.gameObject.AddComponent<Leaving.UI.SteamWisp>();
                Set(wisp, "offset", i / 3f);
                Set(wisp, "period", 3.4f + i * 0.5f);
            }
            AddImage(root.transform, "TinShadow", TeaArt.Shadow(), Color.white, new Vector2(1610f, 186f), new Vector2(230f, 58f));
            AddImage(root.transform, "TinContact", TeaArt.ContactShadow(), Color.white, new Vector2(1603f, 198f), new Vector2(154f, 26f));
            AddImage(root.transform, "Tin", TeaArt.Tin(), Color.white, new Vector2(1600f, 206f), new Vector2(160f, 224f));

            // The cups stand on the cloth between them.
            Vector2 centre = new Vector2(0.5f, 0.5f);
            RectTransform table = AddPanel(root.transform, "Table", centre, centre, new Vector2(0f, -120f), new Vector2(1100f, 360f), Color.white);
            table.GetComponent<Image>().enabled = false;
            Sprite leafSprite = TeaArt.Leaf();

            var cups = new GameObject[slots];
            var teas = new Image[slots];
            var leaves = new GameObject[slots];
            var spills = new Image[slots];
            for (int i = 0; i < slots; i++)
            {
                var cup = new GameObject($"Cup{i + 1}", typeof(RectTransform));
                cup.transform.SetParent(table, false);
                var cupRect = (RectTransform)cup.transform;
                cupRect.anchorMin = cupRect.anchorMax = Vector2.zero;
                cupRect.pivot = Vector2.zero;
                cupRect.anchoredPosition = new Vector2(250f + i * 400f, 60f);
                cupRect.sizeDelta = new Vector2(200f, 240f);

                // A tulip tea glass on a saucer: the tea fills its inside from the bottom and shows its colour
                // through the glass.
                AddImage(cup.transform, "Shadow", TeaArt.Shadow(), Color.white, new Vector2(-20f, -46f), new Vector2(340f, 76f));
                AddImage(cup.transform, "SaucerContact", TeaArt.ContactShadow(), Color.white, new Vector2(-14f, -30f), new Vector2(228f, 30f));
                AddImage(cup.transform, "Saucer", TeaArt.Saucer(), Color.white, new Vector2(-40f, -22f), new Vector2(280f, 60f));
                AddImage(cup.transform, "FootContact", TeaArt.ContactShadow(), Color.white, new Vector2(24f, -6f), new Vector2(160f, 20f));
                // Tea spilled over the saucer when a cup is over-poured; hidden until then.
                Image spill = AddImage(cup.transform, "Spill", TeaArt.Shadow(), Color.white, new Vector2(-50f, -34f), new Vector2(330f, 74f));
                spill.enabled = false;
                Image tea = AddImage(cup.transform, "Tea", TeaArt.TeaFill(), Color.clear, Vector2.zero, new Vector2(200f, 240f));
                tea.type = Image.Type.Filled;
                tea.fillMethod = Image.FillMethod.Vertical;
                tea.fillOrigin = (int)Image.OriginVertical.Bottom;
                tea.fillAmount = 0f;

                var leafGroup = new GameObject("Leaves", typeof(RectTransform));
                leafGroup.transform.SetParent(cup.transform, false);
                Stretch((RectTransform)leafGroup.transform);
                AddImage(leafGroup.transform, "Leaf1", leafSprite, Color.white, new Vector2(56f, 30f), new Vector2(46f, 23f)).transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
                AddImage(leafGroup.transform, "Leaf2", leafSprite, Color.white, new Vector2(104f, 50f), new Vector2(40f, 20f)).transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
                AddImage(leafGroup.transform, "Leaf3", leafSprite, Color.white, new Vector2(78f, 82f), new Vector2(44f, 22f)).transform.localRotation = Quaternion.Euler(0f, 0f, 70f);
                AddImage(leafGroup.transform, "Leaf4", leafSprite, Color.white, new Vector2(120f, 110f), new Vector2(36f, 18f)).transform.localRotation = Quaternion.Euler(0f, 0f, 5f);
                leafGroup.SetActive(false);
                // The glass goes over the tea and the leaves, so they are seen through it.
                AddImage(cup.transform, "Body", TeaArt.Glass(), Color.white, Vector2.zero, new Vector2(200f, 240f));

                cups[i] = cup;
                teas[i] = tea;
                leaves[i] = leafGroup;
                spills[i] = spill;
            }

            // The hands: the narrator's paws and, where someone is there, a hoof. Placed by TeaHands.
            RectTransform kettlePaw = AddHand(root.transform, "PawKettle", TeaArt.PawKettle(), new Vector2(360f, 260f), new Vector2(0.07f, 0.12f));
            RectTransform strainerPaw = AddHand(root.transform, "PawStrainer", TeaArt.Paw(), new Vector2(140f, 300f), new Vector2(0.5f, 1f));
            RectTransform hoof = AddHand(root.transform, "Hoof", TeaArt.Hoof(), new Vector2(260f, 120f), new Vector2(0.26f, 0.38f));

            // The colour to aim for: Wren's note, pinned to the wall, with the little cup drawn and coloured in.
            RectTransform card = AddPanel(root.transform, "SwatchCard", centre, centre, new Vector2(60f, 250f), new Vector2(420f, 130f), PanelColor);
            card.localRotation = Quaternion.Euler(0f, 0f, 2.5f);
            Image swatch = AddImage(card, "Swatch", TeaArt.SwatchFill(), Color.white, new Vector2(30f, 18f), new Vector2(124f, 96f));
            AddImage(card, "SwatchLine", TeaArt.SwatchLine(), Color.white, new Vector2(30f, 18f), new Vector2(124f, 96f));
            TMP_Text swatchLabel = AddText(card, "SwatchLabel", 34f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero,
                new Vector2(170f, 40f), new Vector2(240f, 50f), Cream);
            swatchLabel.text = "this colour";
            Image pin = AddImage(card, "Pin", MenuArt.Pin(), Color.white, new Vector2(196f, 104f), new Vector2(30f, 30f));

            RectTransform counterBox = AddPanel(root.transform, "CounterBox", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -36f), new Vector2(400f, 76f), PanelColor);
            counterBox.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            TMP_Text counter = AddText(counterBox, "Counter", 40f, TextAlignmentOptions.Center, centre, centre, Vector2.zero, new Vector2(380f, 60f), Cream);
            // The hint on a slip along the front of the table; the verdict written large on the wall above the cups.
            RectTransform hintSlip = AddPanel(root.transform, "HintSlip", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 30f), new Vector2(620f, 74f), PanelColor);
            hintSlip.localRotation = Quaternion.Euler(0f, 0f, 0.8f);
            TMP_Text hint = AddText(hintSlip, "Hint", 34f, TextAlignmentOptions.Center, centre, centre, Vector2.zero, new Vector2(600f, 60f), Cream);
            TMP_Text result = AddText(root.transform, "Result", 80f, TextAlignmentOptions.Center, centre, centre,
                new Vector2(0f, 110f), new Vector2(1000f, 120f), Cream);

            // The HUD script lives on the canvas so it stays enabled while its root is hidden.
            HudStyle.Paperize(root.transform);
            result.color = MenuArt.InkColour;
            pin.transform.SetAsLastSibling();
            var hud = canvas.gameObject.AddComponent<TeaSteepingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            SetArray(hud, "cups", cups);
            SetArray(hud, "teas", teas);
            SetArray(hud, "leaves", leaves);
            SetArray(hud, "spills", spills);
            Set(hud, "swatch", swatch);
            Set(hud, "counter", counter);
            Set(hud, "hint", hint);
            Set(hud, "result", result);
            var hands = canvas.gameObject.AddComponent<TeaHands>();
            Set(hands, "minigame", minigame);
            Set(hands, "kettlePaw", kettlePaw);
            Set(hands, "strainerPaw", strainerPaw);
            Set(hands, "hoof", hoof);
            SetArray(hands, "cups", cups.Select(cup => (RectTransform)cup.transform).ToArray());
            return minigame;
        }
    }
}
