using System.Collections;
using UnityEngine;

namespace Leaving.Minigames
{
    /// <summary>
    /// For standalone minigame test scenes: starts the minigame on Play and
    /// restarts it shortly after each win or loss.
    /// </summary>
    public class MinigameTestRunner : MonoBehaviour
    {
        [SerializeField] MinigameController controller;
        [SerializeField] float restartDelay = 3f;

        IEnumerator Start()
        {
            while (true)
            {
                controller.Begin();
                yield return new WaitWhile(() => controller.IsRunning);
                yield return new WaitForSeconds(restartDelay);
            }
        }

        void OnGUI()
        {
            string config = controller.Config != null ? controller.Config.name : "none";
            GUI.Label(new Rect(12, Screen.height - 30, 600, 24),
                $"Test scene  |  config: {config}  |  state: {controller.Minigame.State}");
        }
    }
}
