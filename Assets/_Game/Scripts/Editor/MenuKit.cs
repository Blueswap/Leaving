using Leaving.Player;
using Leaving.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>Buttons and the pause panel, in the same dark boxes and cream text as the rest of the HUD.</summary>
    internal static class MenuKit
    {
        static readonly Color ButtonColour = new Color(0.16f, 0.12f, 0.10f, 0.78f);

        /// <summary>A button: a dark box with a cream label, warming when it is highlighted or selected.</summary>
        internal static Button AddButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, float fontSize = 38f)
        {
            RectTransform box = AddPanel(parent, label + "Button", anchor, new Vector2(0f, 0.5f), position, size, ButtonColour);
            var button = box.gameObject.AddComponent<Button>();
            ColorBlock colours = button.colors;
            colours.normalColor = Color.white;
            colours.highlightedColor = new Color(1f, 0.78f, 0.52f);
            colours.selectedColor = new Color(1f, 0.78f, 0.52f);
            colours.pressedColor = new Color(0.9f, 0.6f, 0.36f);
            colours.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.4f);
            colours.colorMultiplier = 2f;
            colours.fadeDuration = 0.12f;
            button.colors = colours;
            Vector2 centre = new Vector2(0.5f, 0.5f);
            TMP_Text text = AddText(box, "Label", fontSize, TextAlignmentOptions.Left, centre, centre, new Vector2(12f, 0f), size - new Vector2(56f, 8f), Cream);
            text.text = label;
            return button;
        }

        /// <summary>Links buttons top to bottom for keys and the gamepad.</summary>
        internal static void ChainVertically(params Button[] buttons)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Navigation navigation = buttons[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = i > 0 ? buttons[i - 1] : buttons[buttons.Length - 1];
                navigation.selectOnDown = i < buttons.Length - 1 ? buttons[i + 1] : buttons[0];
                buttons[i].navigation = navigation;
            }
        }

        /// <summary>The pause panel on a chapter's HUD, hidden until Esc or Start.</summary>
        internal static PauseMenu BuildPauseMenu(Transform canvas, PlayerMovement player)
        {
            var panelObject = new GameObject("PausePanel", typeof(RectTransform));
            panelObject.transform.SetParent(canvas, false);
            Stretch((RectTransform)panelObject.transform);
            Sprite white = EnsureSprite("UI/White", 8, 8, 8f, (u, v) => Color.white);
            Image dim = AddImage(panelObject.transform, "Dim", white, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero);
            Stretch(dim.rectTransform);

            Vector2 centre = new Vector2(0.5f, 0.5f);
            TMP_Text title = AddText(panelObject.transform, "Title", 64f, TextAlignmentOptions.Center, centre, centre,
                new Vector2(0f, 130f), new Vector2(800f, 90f), Cream);
            title.text = "Paused";
            Button resume = AddButton(panelObject.transform, "Resume", centre, new Vector2(-200f, 20f), new Vector2(400f, 72f));
            Button title2 = AddButton(panelObject.transform, "Return to title", centre, new Vector2(-200f, -70f), new Vector2(400f, 72f));
            ChainVertically(resume, title2);
            TMP_Text note = AddText(panelObject.transform, "Note", 26f, TextAlignmentOptions.Center, centre, centre,
                new Vector2(0f, -160f), new Vector2(900f, 50f), new Color(Cream.r, Cream.g, Cream.b, 0.7f));
            note.text = "The game saves when a chapter ends.";

            var pause = canvas.gameObject.AddComponent<PauseMenu>();
            Set(pause, "panel", panelObject);
            Set(pause, "resumeButton", resume);
            Set(pause, "titleButton", title2);
            Set(pause, "player", player);
            return pause;
        }
    }
}
