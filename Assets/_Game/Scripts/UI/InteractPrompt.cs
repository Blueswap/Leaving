using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Leaving.UI
{
    /// <summary>
    /// Small boxed label that sits above whatever the player can interact with:
    /// a key cap showing the button, then the action.
    /// </summary>
    public class InteractPrompt : MonoBehaviour
    {
        [SerializeField] RectTransform label;
        [SerializeField] TMP_Text text;
        [SerializeField] TMP_Text keyText;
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

            if (text.text != prompt || keyText.text != keyHint || !label.gameObject.activeSelf)
            {
                text.text = prompt;
                keyText.text = keyHint;
                label.gameObject.SetActive(true);
                // The box sizes itself to its contents; rebuild now so it never shows at a stale size.
                LayoutRebuilder.ForceRebuildLayoutImmediate(label);
            }
            label.position = mainCamera.WorldToScreenPoint(worldPosition);
        }

        public void Hide()
        {
            if (label != null && label.gameObject.activeSelf)
                label.gameObject.SetActive(false);
        }
    }
}
