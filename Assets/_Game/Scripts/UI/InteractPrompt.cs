using TMPro;
using UnityEngine;

namespace Leaving.UI
{
    /// <summary>
    /// Small on-screen label that sits above whatever the player can interact with.
    /// </summary>
    public class InteractPrompt : MonoBehaviour
    {
        [SerializeField] RectTransform label;
        [SerializeField] TMP_Text text;
        [SerializeField] string keyHint = "E";

        Camera mainCamera;

        void Awake()
        {
            label.gameObject.SetActive(false);
        }

        public void Show(string prompt, Vector3 worldPosition)
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            text.text = $"[{keyHint}] {prompt}";
            label.position = mainCamera.WorldToScreenPoint(worldPosition);
            label.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (label.gameObject.activeSelf)
                label.gameObject.SetActive(false);
        }
    }
}
