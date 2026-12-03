using System.IO;
using Leaving.Dialogue;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The conversation box, in the same hand as the menus: a sheet of notepaper along the bottom of the screen, the
    /// speaker's name in red serif like the small print on a ticket, the line in handwriting, and choices written on
    /// the same paper with a red maple leaf beside the one that is chosen.
    /// Applied to each chapter's copy of Yarn Spinner's Dialogue System prefab when the scene is built.
    /// </summary>
    internal static class DialogueStyle
    {
        const string OptionPrefabPath = Root + "/Prefabs/UI/OptionItem.prefab";
        const string YarnOptionPrefab = "Packages/dev.yarnspinner.unity/Prefabs/Option Item.prefab";

        /// <summary>A sheet of paper that stretches without stretching its edges (nine-sliced).</summary>
        internal static Sprite Paper()
        {
            string path = $"{Root}/Art/Sprites/Menu/DialoguePaper.png";
            if (!File.Exists(path))
            {
                const int size = 256;
                WritePng(path, size, size, (u, v) =>
                {
                    float x = u * size, y = v * size;
                    // A soft shadow under the sheet, then the sheet with slightly irregular edges.
                    float edge = 10f + (Noise(u, v * 0.2f, 40, 8, 4) - 0.5f) * 3f;
                    bool inside = InBox(x, y, edge, size - edge, edge, size - edge, 10f);
                    if (!inside)
                        return InBox(x - 4f, y + 6f, edge, size - edge, edge, size - edge, 12f) ? new Color(0f, 0f, 0f, 0.25f) : Color.clear;
                    Color colour = Shade(MenuArt.Paper, 1f + (Noise(u, v, 60, 60, 9) - 0.5f) * 0.05f);
                    // A red margin line near the left edge.
                    if (Mathf.Abs(x - 36f) < 1.2f)
                        colour = Color.Lerp(colour, MenuArt.RedInk, 0.4f);
                    return colour;
                });
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.spriteBorder = new Vector4(48f, 40f, 40f, 40f);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static void Apply(GameObject dialogue)
        {
            Sprite paper = Paper();
            Transform canvas = dialogue.transform.Find("Canvas");
            Transform line = canvas.Find("Line Presenter");
            Transform options = canvas.Find("Options Presenter");

            foreach (Transform presenter in new[] { line, options })
            {
                var background = presenter.Find("Background").GetComponent<Image>();
                background.sprite = paper;
                background.type = Image.Type.Sliced;
                background.color = Color.white;
                var layout = presenter.GetComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(78, 56, 34, 34);
                layout.spacing = 6f;
                // A little in from the edges of the screen, like a card laid along the bottom.
                var rect = (RectTransform)presenter;
                rect.sizeDelta = new Vector2(-520f, rect.sizeDelta.y);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 34f);
            }

            var name = line.Find("Character Name").GetComponent<TextMeshProUGUI>();
            name.font = MenuArt.Serif();
            name.fontSize = 30f;
            name.color = MenuArt.RedInk;
            name.characterSpacing = 2f;
            var text = line.Find("Text").GetComponent<TextMeshProUGUI>();
            text.font = MenuArt.Hand();
            text.fontSize = 44f;
            text.color = MenuArt.InkColour;
            text.lineSpacing = 4f;
            var arrow = line.Find("Button Container/Continue Button").GetComponent<Image>();
            arrow.color = MenuArt.RedInk;
            var lastLine = options.Find("Last Line").GetComponent<TextMeshProUGUI>();
            lastLine.font = MenuArt.Hand();
            lastLine.fontSize = 36f;
            lastLine.color = new Color(MenuArt.InkColour.r, MenuArt.InkColour.g, MenuArt.InkColour.b, 0.6f);

            Set(options.GetComponent<OptionsPresenter>(), "optionViewPrefab", EnsureOptionPrefab());
        }

        /// <summary>
        /// The aside strip: small handwriting on a narrow slip of paper, top centre, well out of the way of play.
        /// Returns the presenter that fills it; the strip is hidden until an aside is spoken.
        /// </summary>
        internal static AsidePresenter BuildAside(GameObject host, Transform canvas)
        {
            RectTransform strip = AddPanel(canvas, "Aside Strip", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -36f), new Vector2(760f, 84f), Color.white);
            var paper = strip.GetComponent<Image>();
            paper.sprite = Paper();
            paper.type = Image.Type.Sliced;
            paper.pixelsPerUnitMultiplier = 2.4f;
            strip.localRotation = Quaternion.Euler(0f, 0f, -0.8f);

            TMP_Text speaker = AddText(strip, "Speaker", 22f, TextAlignmentOptions.Left, new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(150f, 40f), MenuArt.RedInk);
            speaker.font = MenuArt.Serif();
            speaker.characterSpacing = 2f;
            TMP_Text text = AddText(strip, "Text", 30f, TextAlignmentOptions.Left, new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(190f, 0f), new Vector2(530f, 64f), MenuArt.InkColour);
            text.font = MenuArt.Hand();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;

            var presenter = host.AddComponent<AsidePresenter>();
            Set(presenter, "panel", strip.gameObject);
            Set(presenter, "text", text);
            Set(presenter, "speaker", speaker);
            strip.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>Yarn's option item, copied into the project and written in the same hand.</summary>
        static OptionItem EnsureOptionPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<OptionItem>(OptionPrefabPath);
            if (existing != null)
            {
                // Keep an existing prefab in the game's current text face.
                GameObject contents = PrefabUtility.LoadPrefabContents(OptionPrefabPath);
                try
                {
                    foreach (TextMeshProUGUI label in contents.GetComponentsInChildren<TextMeshProUGUI>(true))
                        label.font = MenuArt.Hand();
                    PrefabUtility.SaveAsPrefabAsset(contents, OptionPrefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
                return AssetDatabase.LoadAssetAtPath<OptionItem>(OptionPrefabPath);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OptionPrefabPath));
            AssetDatabase.CopyAsset(YarnOptionPrefab, OptionPrefabPath);
            GameObject root = PrefabUtility.LoadPrefabContents(OptionPrefabPath);
            try
            {
                foreach (TextMeshProUGUI label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    label.font = MenuArt.Hand();
                    label.fontSize = 40f;
                }
                var item = root.GetComponent<OptionItem>();
                var serialized = new SerializedObject(item);
                void Look(string state, Color colour, Sprite sprite)
                {
                    SerializedProperty appearance = serialized.FindProperty(state);
                    appearance.FindPropertyRelative("colour").colorValue = colour;
                    appearance.FindPropertyRelative("sprite").objectReferenceValue = sprite;
                }
                Sprite leaf = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Sprites/Menu/Leaf.png");
                Look("normal", new Color(MenuArt.InkColour.r, MenuArt.InkColour.g, MenuArt.InkColour.b, 0.75f), null);
                Look("selected", MenuArt.RedInk, leaf);
                Look("disabled", new Color(0.5f, 0.45f, 0.42f, 0.5f), null);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, OptionPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<OptionItem>(OptionPrefabPath);
        }
    }
}
