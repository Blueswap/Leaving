using UnityEngine;
using UnityEngine.Rendering;

namespace Leaving.Cameras
{
    /// <summary>
    /// Draws see-through things (every painted sprite: canopies, trunks, hedges, grass, leaf piles) back to front
    /// by depth along the camera's view, not by straight-line distance from the camera.
    /// The world is layered flat sprites a few centimetres apart in z, seen through a perspective camera. Sorted by
    /// distance, a clump far to the side counts as farther than one just behind it in the middle of the frame, so
    /// as the camera pans the order flips: a front canopy vanishes behind the one it should cover, a trunk shows
    /// through its leaves, far scenery lays over near. Sorted by view depth, the order is the z the scenes are built with.
    /// </summary>
    static class DepthSorting
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            RenderPipelineManager.beginCameraRendering -= Apply;
            RenderPipelineManager.beginCameraRendering += Apply;
        }

#if UNITY_EDITOR
        // The same in the editor's Scene and Game views, so what is built is what is played.
        [UnityEditor.InitializeOnLoadMethod]
        static void InstallInEditor() => Install();
#endif

        static void Apply(ScriptableRenderContext context, Camera camera)
        {
            if (!camera.orthographic && camera.transparencySortMode != TransparencySortMode.Orthographic)
                camera.transparencySortMode = TransparencySortMode.Orthographic;
        }
    }
}
