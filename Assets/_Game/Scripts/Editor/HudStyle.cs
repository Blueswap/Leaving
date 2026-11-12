using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Puts a minigame's HUD in the same hand as the menus and the conversation box: every dark panel becomes a slip of
    /// paper, the writing on it turns to pencil, and words floating over the scene are handwritten in cream.
    /// </summary>
    internal static class HudStyle
    {
        internal static void Paperize(Transform root)
        {
            Sprite panel = EnsurePanelSprite();
            Sprite paper = DialogueStyle.Paper();
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != panel || !IsDarkPanel(image.color))
                    continue;
                image.sprite = paper;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2.4f;
                image.color = Color.white;
                foreach (TMP_Text text in image.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = MenuArt.Hand();
                    text.color = MenuArt.InkColour;
                }
            }
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.font == MenuArt.Hand())
                    continue;
                text.font = MenuArt.Hand();
                text.fontSize *= 1.1f;
            }
        }

        static bool IsDarkPanel(Color colour) => colour.a < 0.95f && colour.r < 0.3f && colour.g < 0.3f && colour.b < 0.3f;

        /// <summary>A tea glass seen from the side: clear, with a bright rim and edges, so the tea shows through it.</summary>
        internal static Sprite TeaGlass() => EnsureSprite("UI/TeaGlass", 200, 240, 100f, (u, v) =>
        {
            float x = u * 200f, y = v * 240f;
            // Slightly narrower at the bottom, like a tea glass.
            float half = Mathf.Lerp(86f, 98f, v);
            float dx = Mathf.Abs(x - 100f);
            if (dx > half || y < 2f)
                return Color.clear;
            if (half - dx < 5f || y < 8f)
                return new Color(0.96f, 0.98f, 1f, 0.85f);
            if (y > 230f)
                return new Color(1f, 1f, 1f, 0.9f);
            // A long highlight down the left side.
            if (x > 26f && x < 38f && y > 30f && y < 210f)
                return new Color(1f, 1f, 1f, 0.45f);
            return new Color(0.9f, 0.95f, 1f, 0.12f);
        });

        /// <summary>A saucer: a flat ellipse of porcelain with a darker ring where the glass sits.</summary>
        internal static Sprite Saucer() => EnsureSprite("UI/Saucer", 280, 60, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.5f) / 0.5f;
            float r = x * x + y * y;
            if (r > 1f)
                return Color.clear;
            Color porcelain = new Color(0.96f, 0.94f, 0.90f);
            if (r > 0.78f)
                return Shade(porcelain, 0.86f);
            if (r < 0.42f && r > 0.32f)
                return new Color(0.42f, 0.56f, 0.72f);
            return porcelain;
        });
    }
}
