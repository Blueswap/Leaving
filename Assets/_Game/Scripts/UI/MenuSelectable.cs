using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Leaving.UI
{
    /// <summary>
    /// Makes a menu item feel like a thing on a table: when it is selected (by keys, a stick or the mouse) it
    /// slides, lifts, turns straight and grows a little, shows its "selected" marks (a punched hole, a pin), warms
    /// its colour and plays a soft paper sound. Animates in unscaled time so it works while the game is paused.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MenuSelectable : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [Tooltip("The part that moves. Usually a child, so the button's own hit area stays put.")]
        [SerializeField] RectTransform body;
        [SerializeField] Vector2 selectedOffset = new Vector2(28f, 0f);
        [SerializeField] float restAngle;
        [SerializeField] float selectedAngle;
        [SerializeField] float selectedScale = 1.03f;
        [Tooltip("Shown only while selected: a punched hole, a pin, a mark.")]
        [SerializeField] GameObject[] selectedMarks;
        [Tooltip("Tinted towards the warm colour while selected.")]
        [SerializeField] Graphic[] warmed;
        [SerializeField] Color warmColour = new Color(1f, 0.93f, 0.80f);
        [SerializeField] AudioSource selectSound;
        [SerializeField] float speed = 14f;

        Vector2 restPosition;
        Color[] restColours;
        bool selected;
        float amount;

        public bool IsSelected => selected;

        void Awake()
        {
            if (body == null)
                body = (RectTransform)transform;
            restPosition = body.anchoredPosition;
            restColours = new Color[warmed.Length];
            for (int i = 0; i < warmed.Length; i++)
                restColours[i] = warmed[i] != null ? warmed[i].color : Color.white;
            SetMarks(false);
            Apply();
        }

        void OnDisable()
        {
            selected = false;
            amount = 0f;
            SetMarks(false);
            Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            SetMarks(true);
            if (selectSound != null && selectSound.isActiveAndEnabled)
                selectSound.Play();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            SetMarks(false);
        }

        // The mouse selects what it hovers, so keys and mouse never disagree about which item is chosen.
        public void OnPointerEnter(PointerEventData eventData)
        {
            var selectable = GetComponent<Selectable>();
            if (EventSystem.current != null && selectable != null && selectable.IsInteractable())
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void Update()
        {
            float target = selected ? 1f : 0f;
            if (Mathf.Approximately(amount, target))
                return;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * speed * 0.25f);
            Apply();
        }

        void Apply()
        {
            float eased = amount * amount * (3f - 2f * amount);
            body.anchoredPosition = restPosition + selectedOffset * eased;
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(restAngle, selectedAngle, eased));
            body.localScale = Vector3.one * Mathf.Lerp(1f, selectedScale, eased);
            for (int i = 0; i < warmed.Length; i++)
                if (warmed[i] != null)
                    warmed[i].color = Color.Lerp(restColours[i], restColours[i] * warmColour, eased);
        }

        void SetMarks(bool on)
        {
            if (selectedMarks == null)
                return;
            foreach (GameObject mark in selectedMarks)
                if (mark != null)
                    mark.SetActive(on);
        }
    }
}
