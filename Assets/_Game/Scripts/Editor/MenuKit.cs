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

            dim.color = new Color(0.10f, 0.05f, 0.03f, 0.6f);

            // A sheet of notepaper, a little crooked, with a handwritten heading and two tickets on it.
            Vector2 centre = new Vector2(0.5f, 0.5f);
            var sheetObject = new GameObject("Sheet", typeof(RectTransform), typeof(CanvasGroup));
            sheetObject.transform.SetParent(panelObject.transform, false);
            var sheet = (RectTransform)sheetObject.transform;
            sheet.anchorMin = sheet.anchorMax = centre;
            sheet.pivot = centre;
            sheet.sizeDelta = new Vector2(760f, 600f);
            sheet.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            AddImage(sheet, "Shadow", MenuArt.Notepaper(), new Color(0f, 0f, 0f, 0.35f), new Vector2(10f, -12f), new Vector2(760f, 600f));
            AddImage(sheet, "Paper", MenuArt.Notepaper(), Color.white, Vector2.zero, new Vector2(760f, 600f));
            MenuArt.Text(sheet, "Title", "a moment.", MenuArt.Hand(), 86f, MenuArt.InkColour, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -40f), new Vector2(640f, 110f), 1.5f);
            AudioSource paper = MenuArt.AddPaperSound(panelObject.transform);
            Button resume = MenuArt.AddTicket(sheet, "Resume", "01", "back where you were", new Vector2(0f, 0.5f), new Vector2(60f, 40f), 560f, -1f, paper, out _);
            Button title2 = MenuArt.AddTicket(sheet, "Return to title", "02", "the chapter will wait", new Vector2(0f, 0.5f), new Vector2(60f, -100f), 560f, 1f, paper, out _);
            MenuArt.Chain(new Selectable[] { resume, title2 }, false);
            MenuArt.Text(sheet, "Note", "the game keeps your place each time a chapter ends.", MenuArt.Hand(), 30f,
                new Color(MenuArt.InkColour.r, MenuArt.InkColour.g, MenuArt.InkColour.b, 0.75f), TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(66f, 40f), new Vector2(640f, 50f));
            var intro = panelObject.AddComponent<MenuIntro>();
            SetArray(intro, "groups", new[] { sheetObject.GetComponent<CanvasGroup>() });
            Set(intro, "firstDelay", 0f);
            Set(intro, "duration", 0.25f);

            var pause = canvas.gameObject.AddComponent<PauseMenu>();
            Set(pause, "panel", panelObject);
            Set(pause, "resumeButton", resume);
            Set(pause, "titleButton", title2);
            Set(pause, "player", player);
            return pause;
        }
    }
}
