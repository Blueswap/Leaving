using System;
using TMPro;
using UnityEngine;
using Yarn.Unity;

namespace Leaving.Dialogue
{
    /// <summary>
    /// Shows an aside: one line of text on a paper strip, held for a time that depends on its length, then gone.
    /// It has no continue button and no options; the player never answers an aside.
    /// </summary>
    public class AsidePresenter : DialoguePresenterBase
    {
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text text;
        [SerializeField] TMP_Text speaker;

        /// <summary>How long a line stays up: a short one for a moment, a long one long enough to read.</summary>
        public static float SecondsFor(string text) => Mathf.Max(1.6f, 0.06f * text.Length);

        void Awake() => Show(false);

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            string words = line.TextWithoutCharacterName.Text;
            if (text != null)
                text.text = words;
            if (speaker != null)
                speaker.text = line.CharacterName ?? "";
            Show(true);
            try
            {
                await YarnTask.Delay(TimeSpan.FromSeconds(SecondsFor(words)), token.NextContentToken);
            }
            catch (OperationCanceledException)
            {
            }
            Show(false);
        }

        public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;

        public override YarnTask OnDialogueCompleteAsync()
        {
            Show(false);
            return YarnTask.CompletedTask;
        }

        void Show(bool visible)
        {
            if (panel != null)
                panel.SetActive(visible);
        }
    }
}
