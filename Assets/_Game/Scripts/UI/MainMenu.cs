using System.Collections;
using Leaving.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Leaving.UI
{
    /// <summary>
    /// The title screen: Continue (when there is progress), New game, Chapters and Quit. The chapter list offers
    /// every finished chapter and the next one to play. Choosing anything fades to black and loads its scene.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public const string NewGameScene = "Prologue";

        [SerializeField] Button continueButton;
        [SerializeField] Button newGameButton;
        [SerializeField] Button chaptersButton;
        [SerializeField] Button quitButton;
        [SerializeField] GameObject mainPanel;
        [SerializeField] GameObject chapterPanel;
        [Tooltip("One button per chapter, in play order (SaveSystem.Chapters), then Back.")]
        [SerializeField] Button[] chapterButtons;
        [SerializeField] Button backButton;
        [SerializeField] ScreenFader fader;
        [Tooltip("The small print on the Continue ticket: which chapter it goes back to.")]
        [SerializeField] TMP_Text continueDetail;
        [Tooltip("Per chapter card: the picture side, shown once the chapter is open.")]
        [SerializeField] GameObject[] cardFronts;
        [Tooltip("Per chapter card: the back, shown while the chapter is not open yet.")]
        [SerializeField] GameObject[] cardBacks;

        bool leaving;

        public bool IsLeaving => leaving;

        void Start()
        {
            // After the epilogue there is nothing to continue; the chapters stay open from Chapters.
            continueButton.gameObject.SetActive(SaveSystem.HasProgress && SaveSystem.Load().continueScene != PauseMenu.TitleScene);
            continueButton.onClick.AddListener(() => Load(SaveSystem.Load().continueScene));
            if (continueDetail != null)
                continueDetail.text = TitleOf(SaveSystem.Load().continueScene);
            NumberTickets();
            newGameButton.onClick.AddListener(NewGame);
            chaptersButton.onClick.AddListener(ShowChapters);
            quitButton.onClick.AddListener(Quit);
            backButton.onClick.AddListener(ShowMain);
            for (int i = 0; i < chapterButtons.Length && i < SaveSystem.Chapters.Length; i++)
            {
                string scene = SaveSystem.Chapters[i].Scene;
                chapterButtons[i].onClick.AddListener(() => Load(scene));
            }
            ShowMain();
            if (fader != null)
                StartCoroutine(fader.FadeIn(1.2f));
        }

        // Tickets are numbered as they appear, so a hidden Continue doesn't leave New game starting at 02.
        void NumberTickets()
        {
            int number = 1;
            foreach (Button button in new[] { continueButton, newGameButton, chaptersButton, quitButton })
            {
                if (button == null || !button.gameObject.activeSelf)
                    continue;
                foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
                    if (text.name == "Number")
                        text.text = number.ToString("00");
                number++;
            }
        }

        public void NewGame()
        {
            SaveSystem.Clear();
            Load(NewGameScene);
        }

        public void ShowChapters()
        {
            mainPanel.SetActive(false);
            chapterPanel.SetActive(true);
            // A chapter can be chosen once the one before it is finished; the prologue always can.
            bool open = true;
            Button last = null;
            for (int i = 0; i < chapterButtons.Length && i < SaveSystem.Chapters.Length; i++)
            {
                chapterButtons[i].interactable = open;
                if (cardFronts != null && i < cardFronts.Length && cardFronts[i] != null)
                    cardFronts[i].SetActive(open);
                if (cardBacks != null && i < cardBacks.Length && cardBacks[i] != null)
                    cardBacks[i].SetActive(!open);
                if (open)
                    last = chapterButtons[i];
                open = SaveSystem.IsCompleted(SaveSystem.Chapters[i].Scene);
            }
            // Keys and the stick step only through the chapters that are open, with Back below them.
            var openCards = new System.Collections.Generic.List<Button>();
            foreach (Button card in chapterButtons)
                if (card.interactable)
                    openCards.Add(card);
            for (int i = 0; i < openCards.Count; i++)
            {
                Navigation navigation = openCards[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnLeft = openCards[(i - 1 + openCards.Count) % openCards.Count];
                navigation.selectOnRight = openCards[(i + 1) % openCards.Count];
                navigation.selectOnDown = backButton;
                navigation.selectOnUp = null;
                openCards[i].navigation = navigation;
            }
            Navigation backNavigation = backButton.navigation;
            backNavigation.mode = Navigation.Mode.Explicit;
            backNavigation.selectOnUp = last;
            backButton.navigation = backNavigation;
            // Start on the furthest chapter that can be played.
            Select(last != null ? last : backButton);
        }

        public void ShowMain()
        {
            chapterPanel.SetActive(false);
            mainPanel.SetActive(true);
            Select(continueButton.gameObject.activeSelf ? continueButton : newGameButton);
        }

        public void Load(string scene)
        {
            if (leaving || string.IsNullOrEmpty(scene))
                return;
            leaving = true;
            StartCoroutine(LoadRoutine(scene));
        }

        IEnumerator LoadRoutine(string scene)
        {
            if (fader != null)
                yield return fader.FadeOut(1f);
            SceneManager.LoadSceneAsync(scene);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static string TitleOf(string scene)
        {
            foreach ((string Scene, string Title) chapter in SaveSystem.Chapters)
                if (chapter.Scene == scene)
                    return chapter.Title;
            return string.Empty;
        }

        static void Select(Selectable selectable)
        {
            if (EventSystem.current != null && selectable != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }
}
