using System;
using System.Collections;
using System.Collections.Generic;
using Leaving.Player;
using Leaving.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// One per chapter scene. Keeps one area active and moves the player between areas behind a fade.
    /// </summary>
    public class AreaManager : MonoBehaviour
    {
        [SerializeField] Area[] areas;
        [SerializeField] Area startArea;
        [SerializeField] PlayerMovement player;
        [SerializeField] Interactor interactor;
        [SerializeField] ScreenFader fader;
        [Tooltip("The transform the follow camera tracks.")]
        [SerializeField] Transform cameraTarget;

        public IReadOnlyList<Area> Areas => areas;
        public Area StartArea => startArea;
        public Area Current { get; private set; }
        public bool IsTravelling { get; private set; }

        public event Action<Area> AreaChanged;

        // Awake, not Start: the start area's ground must be active before PlayerMovement.Start looks for it.
        void Awake()
        {
            foreach (Area area in areas)
                area.gameObject.SetActive(area == startArea);
            Current = startArea;
            player.SetBounds(startArea.MinX, startArea.MaxX);
        }

        public void Travel(Area target, float arrivalX)
        {
            if (IsTravelling || target == null || target == Current)
                return;

            StartCoroutine(TravelRoutine(target, arrivalX));
        }

        IEnumerator TravelRoutine(Area target, float arrivalX)
        {
            IsTravelling = true;
            player.MovementEnabled = false;
            interactor.enabled = false;
            yield return fader.FadeOut();

            Current.gameObject.SetActive(false);
            target.gameObject.SetActive(true);
            Current = target;
            // The new area's colliders must be known to physics before the player looks for ground.
            Physics.SyncTransforms();

            Vector3 before = cameraTarget.position;
            Vector3 arrival = player.transform.position;
            arrival.x = Mathf.Clamp(arrivalX, target.MinX, target.MaxX);
            player.SetBounds(target.MinX, target.MaxX);
            player.Teleport(arrival);
            // Tells the follow camera its target jumped, so it cuts instead of sweeping across.
            CinemachineCore.OnTargetObjectWarped(cameraTarget, cameraTarget.position - before);

            AreaChanged?.Invoke(target);
            yield return fader.FadeIn();

            player.MovementEnabled = true;
            interactor.enabled = true;
            IsTravelling = false;
        }
    }
}
