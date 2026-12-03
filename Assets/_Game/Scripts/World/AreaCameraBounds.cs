using Unity.Cinemachine;
using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// On the follow camera: stops the camera scrolling at the ends of the current area, so the edge of the screen
    /// is the end of the walk. Without it the camera kept following to the walk limit and the world carried on past
    /// it, so the player stopped mid-street for no reason they could see. The view is kept a little past each limit
    /// (margin), where the area's edge props stand (EdgeKit): a hedge, a wall, the end of a platform, or a signpost
    /// for the way on. An area narrower than the view is centred.
    /// </summary>
    [AddComponentMenu("Leaving/Area Camera Bounds")]
    public class AreaCameraBounds : CinemachineExtension
    {
        [SerializeField] AreaManager manager;
        [Tooltip("How far past the walk limit the view may reach, in units, so the edge prop shows.")]
        [SerializeField] float margin = 2.6f;
        [Tooltip("World z of the plane the player walks on.")]
        [SerializeField] float walkPlaneZ = 0f;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || manager == null || manager.Current == null)
                return;
            Area area = manager.Current;
            Vector3 position = state.RawPosition;
            float distance = Mathf.Abs(walkPlaneZ - position.z);
            float halfHeight = distance * Mathf.Tan(state.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * state.Lens.Aspect;
            float low = area.MinX - margin + halfWidth, high = area.MaxX + margin - halfWidth;
            position.x = low > high ? (low + high) * 0.5f : Mathf.Clamp(position.x, low, high);
            state.RawPosition = position;
        }
    }
}
