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

        bool leaving;

        public bool IsLeaving => leaving;

        void Start()
        {
            // After the epilogue there is nothing to continue; the chapters stay open from Chapters.
            continueButton.gameObject.SetActive(SaveSystem.HasProgress && SaveSystem.Load().continueScene != PauseMenu.TitleScene);
            continueButton.onClick.AddListener(() => Load(SaveSystem.Load().continueScene));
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
            for (int i = 0; i < chapterButtons.Length && i < SaveSystem.Chapters.Length; i++)
            {
                chapterButtons[i].interactable = open;
                open = SaveSystem.IsCompleted(SaveSystem.Chapters[i].Scene);
            }
            Select(chapterButtons.Length > 0 ? chapterButtons[0] : backButton);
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

        static void Select(Selectable selectable)
        {
            if (EventSystem.current != null && selectable != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }
}
