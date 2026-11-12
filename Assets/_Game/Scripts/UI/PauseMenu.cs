using Leaving.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Leaving.UI
{
    /// <summary>
    /// Esc or the gamepad's Start pauses the chapter: time stops and a small panel offers Resume and Return to
    /// title. Progress is saved only at chapter boundaries, so returning mid-chapter replays it from its start.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public const string TitleScene = "MainMenu";

        [SerializeField] GameObject panel;
        [SerializeField] Button resumeButton;
        [SerializeField] Button titleButton;
        [SerializeField] PlayerMovement player;

        bool playerCouldMove;

        public bool IsPaused { get; private set; }

        void Start()
        {
            panel.SetActive(false);
            resumeButton.onClick.AddListener(Resume);
            titleButton.onClick.AddListener(ReturnToTitle);
        }

        void Update()
        {
            bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                           (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
            if (!pressed)
                return;
            if (IsPaused)
                Resume();
            else
                Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            playerCouldMove = player != null && player.MovementEnabled;
            if (player != null)
                player.MovementEnabled = false;
            panel.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            panel.SetActive(false);
            if (player != null && playerCouldMove)
                player.MovementEnabled = true;
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(TitleScene);
        }

        void OnDestroy()
        {
            if (IsPaused)
                Time.timeScale = 1f;
        }
    }
}
