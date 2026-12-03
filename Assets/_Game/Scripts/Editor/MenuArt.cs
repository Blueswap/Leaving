using System.IO;
using Leaving.Core;
using Leaving.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The look of the menus: two cuts of one typeface (Literata semi-bold display for titles, Literata regular for text, SIL Open
    /// Font Licence, in Art/Fonts with their licences), paper tickets for options, postcards for chapters, and the
    /// pieces they are built from. A menu option is a ticket because the narrator keeps every ticket; a chapter is a
    /// postcard with a picture of that autumn on it.
    /// </summary>
    internal static class MenuArt
    {
        const string FontFolder = Root + "/Art/Fonts";
        const string Folder = "Menu";

        internal static readonly Color Paper = new Color(0.97f, 0.93f, 0.84f);
        internal static readonly Color InkColour = new Color(0.22f, 0.16f, 0.13f);
        internal static readonly Color RedInk = new Color(0.70f, 0.24f, 0.18f);
        internal static readonly Color Warm = new Color(1f, 0.84f, 0.58f);

        // ---------------------------------------------------------------- fonts

        // One family for everything: Literata, a warm book typeface made for long reading (SIL OFL). The handwriting
        // font it replaced read as a template; a printed storybook suits the game better. The display cut, semi-bold,
        // is for names, titles and signs; the text cut, regular, for everything read at length. Sizes across the game
        // were set for the old handwriting, which ran small for its size, so each face carries a scale that brings it
        // to the same apparent size without touching every size in the code.
        internal static TMP_FontAsset Serif() => EnsureFont("Literata36pt-SemiBold", 0.86f);
        internal static TMP_FontAsset Hand() => EnsureFont("Literata-Regular", 0.8f);

        static TMP_FontAsset EnsureFont(string name, float scale)
        {
            string assetPath = $"{FontFolder}/{name} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                Scale(existing, scale);
                return existing;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{name}.ttf");
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = name + " SDF";
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            // Fill the atlas with the characters the menus use, so the first frame does not stutter.
            asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:'!?-·/()&—’“”", out string _);
            Scale(asset, scale);
            AssetDatabase.SaveAssets();
            return asset;
        }

        static void Scale(TMP_FontAsset asset, float scale)
        {
            UnityEngine.TextCore.FaceInfo face = asset.faceInfo;
            if (Mathf.Approximately(face.scale, scale))
                return;
            face.scale = scale;
            asset.faceInfo = face;
            EditorUtility.SetDirty(asset);
        }

        internal static TMP_Text Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Color colour,
            TextAlignmentOptions alignment, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 box, float angle = 0f)
        {
            TMP_Text label = AddText(parent, name, size, alignment, anchor, pivot, position, box, colour);
            label.font = font;
            label.text = text;
            label.raycastTarget = false;
            label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            return label;
        }

        // ---------------------------------------------------------------- painted pieces

        static float PaperGrain(float u, float v, int seed) => (Noise(u, v, 90, 30, seed) - 0.5f) * 0.05f + (Noise(u, v, 400, 120, seed + 1) - 0.5f) * 0.03f;

        /// <summary>A bus ticket: cream card, a stub on the left behind a perforated line, a thin printed border.</summary>
        internal static Sprite Ticket() => EnsureSprite($"{Folder}/Ticket", 1120, 220, 200f, (u, v) =>
        {
            float x = u * 1120f, y = v * 220f;
            const float stub = 220f;
            // Notches where the perforation meets the edges, and softly rounded corners.
            if (InCircle(x, y, stub, 0f, 16f) || InCircle(x, y, stub, 220f, 16f) || !InBox(x, y, 4f, 1116f, 4f, 216f, 14f))
                return Color.clear;
            Color colour = Shade(Paper, 1f + PaperGrain(u, v, 3));
            // The stub is a shade darker, handled more.
            if (x < stub)
                colour = Shade(colour, 0.95f);
            // Perforation: a column of small holes.
            if (Mathf.Abs(x - stub) < 3.5f && Mathf.Repeat(y, 16f) < 8f)
                return Color.clear;
            // Printed border on the main part, in red ink.
            bool border = x > stub + 16f && x < 1100f && y > 16f && y < 204f &&
                          (Mathf.Abs(x - (stub + 16f)) < 2f || Mathf.Abs(x - 1100f) < 2f || Mathf.Abs(y - 16f) < 2f || Mathf.Abs(y - 204f) < 2f);
            if (border)
                colour = Color.Lerp(colour, RedInk, 0.75f);
            // A faint fold line across the middle, from a pocket.
            if (Mathf.Abs(x - 700f) < 1.2f)
                colour = Shade(colour, 0.93f);
            return colour;
        });

        /// <summary>A postcard's face: cream card with a white-bordered photo window (the picture sits on top).</summary>
        internal static Sprite CardFront() => EnsureSprite($"{Folder}/CardFront", 460, 600, 200f, (u, v) =>
        {
            float x = u * 460f, y = v * 600f;
            if (!InBox(x, y, 4f, 456f, 4f, 596f, 10f))
                return Color.clear;
            Color colour = Shade(Paper, 1f + PaperGrain(u, v, 5));
            // A shadow line inside the photo window, so the picture looks set into the card.
            if (x > 22f && x < 438f && y > 238f && y < 578f && (y > 576f || x < 24f))
                colour = Shade(colour, 0.85f);
            return colour;
        });

        /// <summary>A postcard's back: a dividing line, address lines and a stamp box.</summary>
        internal static Sprite CardBack() => EnsureSprite($"{Folder}/CardBack", 460, 600, 200f, (u, v) =>
        {
            float x = u * 460f, y = v * 600f;
            if (!InBox(x, y, 4f, 456f, 4f, 596f, 10f))
                return Color.clear;
            Color colour = Shade(new Color(0.93f, 0.89f, 0.80f), 1f + PaperGrain(u, v, 7));
            Color ink = Color.Lerp(colour, InkColour, 0.35f);
            if (Mathf.Abs(x - 230f) < 1.6f && y > 60f && y < 470f)
                return ink;
            for (int i = 0; i < 4; i++)
                if (x > 260f && x < 420f && Mathf.Abs(y - (120f + i * 70f)) < 1.4f)
                    return ink;
            // The stamp box, dotted.
            bool stampEdge = (Mathf.Abs(x - 340f) < 1.6f || Mathf.Abs(x - 430f) < 1.6f) && y > 470f && y < 570f ||
                             (Mathf.Abs(y - 470f) < 1.6f || Mathf.Abs(y - 570f) < 1.6f) && x > 340f && x < 430f;
            if (stampEdge && Mathf.Repeat(x + y, 10f) < 6f)
                return Color.Lerp(colour, RedInk, 0.6f);
            return colour;
        });

        /// <summary>A sheet of notepaper: faint ruled lines and a red margin, for the pause menu.</summary>
        internal static Sprite Notepaper() => EnsureSprite($"{Folder}/Notepaper", 760, 600, 200f, (u, v) =>
        {
            float x = u * 760f, y = v * 600f;
            if (!InBox(x, y, 4f, 756f, 4f, 596f, 8f))
                return Color.clear;
            Color colour = Shade(Paper, 1f + PaperGrain(u, v, 11));
            if (Mathf.Abs(x - 44f) < 1.4f)
                return Color.Lerp(colour, RedInk, 0.45f);
            if (y < 500f && Mathf.Repeat(y, 46f) < 1.6f)
                return Color.Lerp(colour, new Color(0.45f, 0.55f, 0.7f), 0.25f);
            return colour;
        });

        /// <summary>A round pin with a highlight, for the chosen postcard.</summary>
        internal static Sprite Pin() => EnsureSprite($"{Folder}/Pin", 64, 64, 100f, (u, v) =>
        {
            float x = u * 64f, y = v * 64f;
            if (!InCircle(x, y, 32f, 32f, 26f))
                return InCircle(x, y, 35f, 29f, 27f) ? new Color(0f, 0f, 0f, 0.3f) : Color.clear;
            Color colour = new Color(0.78f, 0.22f, 0.18f);
            if (InCircle(x, y, 25f, 40f, 8f))
                colour = new Color(1f, 0.7f, 0.62f);
            return InCircle(x, y, 32f, 32f, 26f) && !InCircle(x, y, 30f, 34f, 25f) ? Shade(colour, 0.75f) : colour;
        });

        /// <summary>A soft warm shade from the left edge, so the title and tickets read over the bright sky.</summary>
        internal static Sprite LeftShade() => EnsureSprite($"{Folder}/LeftShade", 256, 16, 100f, (u, v) =>
            new Color(0.16f, 0.08f, 0.05f, 0.72f * Mathf.Pow(1f - u, 1.6f)));

        /// <summary>A leaf for the drifting leaves: a maple shape, white, tinted per leaf.</summary>
        internal static Sprite MenuLeaf() => EnsureSprite($"{Folder}/Leaf", 128, 128, 100f, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.45f;
            float angle = Mathf.Atan2(y, x), radius = Mathf.Sqrt(x * x + y * y);
            // Five lobes, pointed, like a maple leaf.
            float lobes = 0.30f + 0.12f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 2.5f + 1.57f)), 0.6f);
            bool stem = Mathf.Abs(u - 0.5f) < 0.02f && v < 0.2f && v > 0.02f;
            if (radius > lobes && !stem)
                return Color.clear;
            bool vein = Mathf.Abs(u - 0.5f) < 0.012f && v > 0.2f;
            return vein ? new Color(0.8f, 0.8f, 0.8f, 1f) : Color.white;
        });

        // ---------------------------------------------------------------- chapter pictures

        internal static string CardPicturePath(string scene) => $"{Root}/Art/Sprites/{Folder}/Card_{scene}.png";

        /// <summary>
        /// Renders the picture on each chapter's postcard: the chapter's opening view, from a little further back
        /// than the play camera. Kept once made. Opens each scene in turn, so call it between scene builds.
        /// </summary>
        internal static void StageCardPictures()
        {
            foreach ((string scene, string _) in SaveSystem.Chapters)
            {
                string path = CardPicturePath(scene);
                string scenePath = $"{Root}/Scenes/{scene}.unity";
                if (File.Exists(path) || !File.Exists(scenePath))
                    continue;
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var player = Object.FindAnyObjectByType<Leaving.Player.PlayerMovement>();
                var manager = Object.FindAnyObjectByType<Leaving.World.AreaManager>();
                if (manager != null)
                    foreach (var area in manager.Areas)
                        area.gameObject.SetActive(area == manager.StartArea);
                Camera camera = Camera.main;
                var brain = camera.GetComponent<Unity.Cinemachine.CinemachineBrain>();
                if (brain != null)
                    brain.enabled = false;
                Vector3 at = player != null ? player.transform.position : Vector3.zero;
                camera.transform.SetPositionAndRotation(at + new Vector3(2.2f, 2f, -11f), Quaternion.Euler(3f, 0f, 0f));
                camera.fieldOfView = 46f;

                const int width = 640, height = 480;
                var target = new RenderTexture(width, height, 24);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                camera.targetTexture = null;
                RenderTexture.active = null;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                target.Release();
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        internal static Sprite CardPicture(string scene) => AssetDatabase.LoadAssetAtPath<Sprite>(CardPicturePath(scene));

        // ---------------------------------------------------------------- built pieces

        /// <summary>
        /// A ticket button: the ticket, a stub number, the label in handwriting and a line of small print. Slides out
        /// and gets its stub punched when selected.
        /// </summary>
        internal static Button AddTicket(Transform parent, string label, string number, string detail, Vector2 anchor, Vector2 position,
            float width, float angle, AudioSource sound, out TMP_Text detailText)
        {
            float height = width * 220f / 1120f;
            var slot = new GameObject(label + "Ticket", typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(parent, false);
            var slotRect = (RectTransform)slot.transform;
            slotRect.anchorMin = slotRect.anchorMax = anchor;
            slotRect.pivot = new Vector2(0f, 0.5f);
            slotRect.anchoredPosition = position;
            slotRect.sizeDelta = new Vector2(width, height);
            // The slot is the hit area; it draws nothing.
            slot.GetComponent<Image>().color = Color.clear;

            var bodyObject = new GameObject("Body", typeof(RectTransform));
            bodyObject.transform.SetParent(slot.transform, false);
            var body = (RectTransform)bodyObject.transform;
            Stretch(body);
            Image shadow = AddImage(body, "Shadow", Ticket(), new Color(0f, 0f, 0f, 0.28f), new Vector2(6f, -8f), new Vector2(width, height));
            Image paper = AddImage(body, "Paper", Ticket(), Color.white, Vector2.zero, new Vector2(width, height));
            paper.raycastTarget = false;
            shadow.raycastTarget = false;

            float stub = width * 220f / 1120f;
            Vector2 left = new Vector2(0f, 0.5f);
            Text(body, "Number", number, Serif(), height * 0.24f, RedInk, TextAlignmentOptions.Center, left, new Vector2(0.5f, 0.5f),
                new Vector2(stub * 0.5f, -height * 0.2f), new Vector2(stub, height * 0.4f));
            Text(body, "No", "NO.", Serif(), height * 0.13f, RedInk, TextAlignmentOptions.Center, left, new Vector2(0.5f, 0.5f),
                new Vector2(stub * 0.5f, height * 0.04f), new Vector2(stub, height * 0.2f));
            GameObject hole = AddImage(body, "Punch", EnsureSprite("UI/Disc", 128, 128, 128f, (u, v) => InCircle(u * 128f, v * 128f, 64f, 64f, 63f) ? Color.white : Color.clear),
                new Color(0.18f, 0.10f, 0.07f, 0.85f), new Vector2(stub * 0.5f - height * 0.08f, height * 0.7f), new Vector2(height * 0.16f, height * 0.16f)).gameObject;
            TMP_Text text = Text(body, "Label", label, Hand(), height * 0.46f, InkColour, TextAlignmentOptions.Left, left, new Vector2(0f, 0.5f),
                new Vector2(stub + width * 0.05f, height * 0.08f), new Vector2(width * 0.7f, height * 0.6f));
            detailText = Text(body, "Detail", detail, Serif(), height * 0.15f, RedInk, TextAlignmentOptions.Left, left, new Vector2(0f, 0.5f),
                new Vector2(stub + width * 0.05f, -height * 0.27f), new Vector2(width * 0.7f, height * 0.25f));

            var button = slot.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = paper;
            var selectable = slot.AddComponent<MenuSelectable>();
            Set(selectable, "body", body);
            Set(selectable, "selectedOffset", new Vector2(width * 0.06f, 0f));
            Set(selectable, "restAngle", angle);
            Set(selectable, "selectedAngle", 0f);
            Set(selectable, "selectedScale", 1.03f);
            SetArray(selectable, "selectedMarks", new Object[] { hole });
            SetArray(selectable, "warmed", new Object[] { paper });
            Set(selectable, "selectSound", sound);
            text.name = "Label";
            return button;
        }

        /// <summary>A postcard button with a picture side and a back; the back says "not yet".</summary>
        internal static Button AddPostcard(Transform parent, string title, Sprite picture, Vector2 position, float angle, AudioSource sound,
            out GameObject front, out GameObject back)
        {
            const float width = 230f, height = 300f;
            var slot = new GameObject(title + "Card", typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(parent, false);
            var slotRect = (RectTransform)slot.transform;
            slotRect.anchorMin = slotRect.anchorMax = new Vector2(0.5f, 0.5f);
            slotRect.pivot = new Vector2(0.5f, 0.5f);
            slotRect.anchoredPosition = position;
            slotRect.sizeDelta = new Vector2(width, height);
            slot.GetComponent<Image>().color = Color.clear;

            var bodyObject = new GameObject("Body", typeof(RectTransform));
            bodyObject.transform.SetParent(slot.transform, false);
            var body = (RectTransform)bodyObject.transform;
            Stretch(body);
            AddImage(body, "Shadow", CardFront(), new Color(0f, 0f, 0f, 0.3f), new Vector2(7f, -9f), new Vector2(width, height)).raycastTarget = false;

            front = new GameObject("Front", typeof(RectTransform));
            front.transform.SetParent(body, false);
            Stretch((RectTransform)front.transform);
            Image card = AddImage(front.transform, "Card", CardFront(), Color.white, Vector2.zero, new Vector2(width, height));
            card.raycastTarget = false;
            Image photo = AddImage(front.transform, "Picture", picture, picture != null ? Color.white : new Color(0.6f, 0.5f, 0.4f),
                new Vector2(11f, 119f), new Vector2(208f, 170f));
            photo.raycastTarget = false;
            Text(front.transform, "Title", title, Hand(), 30f, InkColour, TextAlignmentOptions.Center, Vector2.zero, new Vector2(0.5f, 0f),
                new Vector2(width * 0.5f, 18f), new Vector2(width - 24f, 92f));

            back = new GameObject("Back", typeof(RectTransform));
            back.transform.SetParent(body, false);
            Stretch((RectTransform)back.transform);
            AddImage(back.transform, "Card", CardBack(), Color.white, Vector2.zero, new Vector2(width, height)).raycastTarget = false;
            Text(back.transform, "NotYet", "not yet", Hand(), 34f, new Color(InkColour.r, InkColour.g, InkColour.b, 0.75f), TextAlignmentOptions.Center,
                Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(width * 0.27f, height * 0.5f), new Vector2(110f, 60f), 74f);
            back.SetActive(false);

            GameObject pin = AddImage(body, "Pin", Pin(), Color.white, new Vector2(width * 0.5f - 18f, height - 30f), new Vector2(36f, 36f)).gameObject;
            pin.GetComponent<Image>().raycastTarget = false;

            var button = slot.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = card;
            var selectable = slot.AddComponent<MenuSelectable>();
            Set(selectable, "body", body);
            Set(selectable, "selectedOffset", new Vector2(0f, 46f));
            Set(selectable, "restAngle", angle);
            Set(selectable, "selectedAngle", 0f);
            Set(selectable, "selectedScale", 1.14f);
            SetArray(selectable, "selectedMarks", new Object[] { pin });
            SetArray(selectable, "warmed", new Object[] { card });
            Set(selectable, "selectSound", sound);
            return button;
        }

        /// <summary>A soft paper sound for selecting a ticket or a card.</summary>
        internal static AudioSource AddPaperSound(Transform parent)
        {
            var source = new GameObject("PaperSound").AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.clip = AudioKit.Paper();
            source.playOnAwake = false;
            source.volume = 0.5f;
            source.ignoreListenerPause = true;
            return source;
        }

        internal static CanvasGroup Group(Transform parent, string name)
        {
            var group = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            group.transform.SetParent(parent, false);
            Stretch((RectTransform)group.transform);
            return group.GetComponent<CanvasGroup>();
        }

        /// <summary>Links selectables in a ring along one axis.</summary>
        internal static void Chain(Selectable[] items, bool horizontal, Selectable below = null)
        {
            for (int i = 0; i < items.Length; i++)
            {
                Navigation navigation = items[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                Selectable previous = items[(i - 1 + items.Length) % items.Length], next = items[(i + 1) % items.Length];
                if (horizontal)
                {
                    navigation.selectOnLeft = previous;
                    navigation.selectOnRight = next;
                    navigation.selectOnDown = below;
                }
                else
                {
                    navigation.selectOnUp = previous;
                    navigation.selectOnDown = next;
                }
                items[i].navigation = navigation;
            }
        }
    }
}
