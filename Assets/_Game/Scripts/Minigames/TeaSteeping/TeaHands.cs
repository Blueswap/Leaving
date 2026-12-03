using System.Collections;
using UnityEngine;

namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>
    /// The hands over the table. The narrator's paws: one on the kettle, tilting it as the cup fills, one lifting the
    /// strainer out. Where someone is there, a hoof: it slides the cup in at the start of a level, taps the table
    /// while it waits, and steadies a cup that is about to spill.
    /// </summary>
    public class TeaHands : MonoBehaviour
    {
        const float MaxTilt = 38f;
        const float Follow = 9f;

        [SerializeField] TeaSteepingMinigame minigame;
        [Tooltip("The paw on the kettle; its pivot is the spout.")]
        [SerializeField] RectTransform kettlePaw;
        [Tooltip("The paw with the strainer; its pivot is the top.")]
        [SerializeField] RectTransform strainerPaw;
        [Tooltip("Someone's hoof; its pivot is the hoof itself.")]
        [SerializeField] RectTransform hoof;
        [Tooltip("The cups on the table, one per slot.")]
        [SerializeField] RectTransform[] cups;
        [Tooltip("Where the hoof waits, as a screen offset from the cup it will tap beside.")]
        [SerializeField] Vector2 hoofRestOffset = new Vector2(330f, -70f);
        [SerializeField] Vector2 cupTopOffset = new Vector2(100f, 240f);

        bool pawsShown;
        bool hoofShown;
        bool sliding;
        Vector3 kettleVelocity;
        Vector3 hoofHome;
        Coroutine hoofRoutine;
        Coroutine strainerRoutine;
        Vector2[] cupHomes;

        /// <summary>The narrator's paws are in frame.</summary>
        public bool PawsVisible => pawsShown && kettlePaw.gameObject.activeInHierarchy;
        /// <summary>Someone's hoof is in frame (resting at the table's edge, tapping, steadying or sliding a cup).</summary>
        public bool HoofVisible => hoofShown && hoof.gameObject.activeInHierarchy;

        void Awake() => HideAll();

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnLevelStarted += HandleLevelStarted;
            minigame.OnLeavesLifted += HandleLifted;
            minigame.OnTalk += HandleTalk;
            minigame.OnTornDown += HideAll;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnLevelStarted -= HandleLevelStarted;
            minigame.OnLeavesLifted -= HandleLifted;
            minigame.OnTalk -= HandleTalk;
            minigame.OnTornDown -= HideAll;
        }

        void HideAll()
        {
            StopAllCoroutines();
            hoofRoutine = strainerRoutine = null;
            pawsShown = hoofShown = sliding = false;
            kettlePaw.gameObject.SetActive(false);
            strainerPaw.gameObject.SetActive(false);
            hoof.gameObject.SetActive(false);
        }

        void HandleBegan()
        {
            HideAll();
            if (cupHomes == null || cupHomes.Length != cups.Length)
            {
                cupHomes = new Vector2[cups.Length];
                for (int i = 0; i < cups.Length; i++)
                    cupHomes[i] = cups[i].anchoredPosition;
            }
            for (int i = 0; i < cups.Length; i++)
                cups[i].anchoredPosition = cupHomes[i];
        }

        void HandleLevelStarted(int level, int count)
        {
            pawsShown = true;
            kettlePaw.gameObject.SetActive(true);
            strainerPaw.gameObject.SetActive(false);
            kettlePaw.position = KettleRest(Mathf.Clamp(minigame.Selected, 0, cups.Length - 1));
            kettlePaw.localRotation = Quaternion.identity;

            for (int i = 0; i < cups.Length; i++)
                cups[i].anchoredPosition = cupHomes[i];

            hoofShown = minigame.Settings.companionHands;
            hoof.gameObject.SetActive(hoofShown);
            if (!hoofShown)
                return;

            hoofHome = HoofRest(count - 1);
            hoof.position = hoofHome;
            if (hoofRoutine != null)
                StopCoroutine(hoofRoutine);
            hoofRoutine = StartCoroutine(SlideCupIn(count - 1));
        }

        void Update()
        {
            if (!pawsShown)
                return;

            TeaCup cup = minigame.Cup;
            int slot = Mathf.Clamp(minigame.Selected, 0, cups.Length - 1);
            bool pouring = minigame.StepRunning && cup != null && cup.Phase == CupPhase.Pouring && cup.Fill > 0f;
            Vector3 target = pouring ? SpoutOver(slot) : KettleRest(slot);
            float tilt = 0f;
            if (pouring)
            {
                tilt = -Mathf.Min(cup.Fill, 1.15f) * MaxTilt;
                // Over-pouring: the kettle shakes.
                if (cup.Fill > 1f)
                    tilt += Mathf.Sin(Time.time * 50f) * 2.5f;
            }
            kettlePaw.position = Vector3.SmoothDamp(kettlePaw.position, target, ref kettleVelocity, 1f / Follow);
            kettlePaw.localRotation = Quaternion.Lerp(kettlePaw.localRotation, Quaternion.Euler(0f, 0f, tilt), Time.deltaTime * 14f);
        }

        Vector3 CupTop(int slot) => cups[slot].TransformPoint(cupTopOffset);

        // The spout just over the rim, the kettle's body up and to the right.
        Vector3 SpoutOver(int slot) => CupTop(slot) + new Vector3(-10f, 36f, 0f);
        Vector3 KettleRest(int slot) => CupTop(slot) + new Vector3(260f, 190f, 0f);
        Vector3 HoofRest(int slot) => cups[slot].TransformPoint(Vector3.zero) + (Vector3)hoofRestOffset + new Vector3(0f, 50f, 0f);

        void HandleLifted(int index)
        {
            if (strainerRoutine != null)
                StopCoroutine(strainerRoutine);
            strainerRoutine = StartCoroutine(LiftStrainer(Mathf.Clamp(index, 0, cups.Length - 1)));
        }

        // The strainer paw reaches down into the cup, then draws the leaves up and away.
        IEnumerator LiftStrainer(int slot)
        {
            strainerPaw.gameObject.SetActive(true);
            strainerPaw.localRotation = Quaternion.identity;
            Vector3 above = CupTop(slot) + new Vector3(0f, 520f, 0f);
            Vector3 low = CupTop(slot) + new Vector3(0f, 130f, 0f);
            Vector3 away = CupTop(slot) + new Vector3(60f, 640f, 0f);
            yield return Glide(strainerPaw, above, low, 0.3f);
            yield return Glide(strainerPaw, low, away, 0.55f);
            strainerPaw.gameObject.SetActive(false);
            strainerRoutine = null;
        }

        void HandleTalk(string eventName)
        {
            if (!hoofShown || sliding)
                return;
            if (eventName == "idle")
                Restart(Tap());
            else if (eventName == "steadied")
                Restart(Steady());
        }

        void Restart(IEnumerator routine)
        {
            if (hoofRoutine != null)
                StopCoroutine(hoofRoutine);
            hoofRoutine = StartCoroutine(routine);
        }

        // Taps the table twice with a hoof, waiting.
        IEnumerator Tap()
        {
            Vector3 down = hoofHome + new Vector3(0f, -22f, 0f);
            for (int i = 0; i < 2; i++)
            {
                yield return Glide(hoof, hoofHome, down, 0.09f);
                yield return Glide(hoof, down, hoofHome, 0.14f);
            }
            hoofRoutine = null;
        }

        // Reaches over to the cup that was about to spill, holds it, goes back.
        IEnumerator Steady()
        {
            int slot = 0;
            for (int i = 0; i < minigame.Cups.Count; i++)
                if (minigame.Cups[i].Steadied)
                    slot = i;
            slot = Mathf.Clamp(slot, 0, cups.Length - 1);
            Vector3 beside = CupTop(slot) + new Vector3(150f, -90f, 0f);
            yield return Glide(hoof, hoof.position, beside, 0.25f);
            yield return new WaitForSeconds(0.9f);
            yield return Glide(hoof, beside, hoofHome, 0.35f);
            hoofRoutine = null;
        }

        // Pushes the cup in from the right to its place, then goes back to rest.
        IEnumerator SlideCupIn(int slot)
        {
            RectTransform cup = cups[slot];
            Vector2 home = cupHomes[slot];
            Vector2 start = home + new Vector2(640f, 0f);
            Vector3 push = new Vector3(190f, 60f, 0f);
            sliding = true;
            cup.anchoredPosition = start;
            const float seconds = 0.9f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                cup.anchoredPosition = Vector2.Lerp(start, home, k);
                hoof.position = cup.TransformPoint(Vector3.zero) + push;
                yield return null;
            }
            cup.anchoredPosition = home;
            sliding = false;
            yield return Glide(hoof, hoof.position, hoofHome, 0.4f);
            hoofRoutine = null;
        }

        static IEnumerator Glide(RectTransform what, Vector3 from, Vector3 to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                what.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            what.position = to;
        }
    }
}
