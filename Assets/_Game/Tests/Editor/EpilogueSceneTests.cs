using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Leaving.Tests
{
    /// <summary>The epilogue's hill is winter all the way to the horizon; Chapter 5's is still autumn.</summary>
    public class EpilogueSceneTests
    {
        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        static Transform Backdrop(string path)
        {
            Scene scene = SceneTestUtility.Open(path);
            Transform hill = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Hill" && t.GetComponent<Leaving.World.Area>() != null);
            Transform backdrop = hill.Find("Environment/Backdrop");
            Assert.IsNotNull(backdrop, "The hill has its view.");
            return backdrop;
        }

        [Test]
        public void EpilogueHill_ViewIsSnow_NoAutumnForestRiverOrSun()
        {
            Transform backdrop = Backdrop("Assets/_Game/Scenes/Epilogue.unity");
            Transform house = backdrop.Find("House");
            var meshes = backdrop.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.IsChildOf(house)).ToList();
            Assert.IsNotEmpty(meshes);
            foreach (MeshRenderer renderer in meshes)
                foreach (Material material in renderer.sharedMaterials)
                    Assert.IsTrue(material.name.StartsWith("Winter_"), $"{renderer.name} still uses the autumn material '{material.name}'.");
            Assert.IsTrue(meshes.Any(r => r.sharedMaterials.Any(m => m.name == "Winter_ValleyPatchwork")), "The valley is snow.");

            foreach (SpriteRenderer sprite in backdrop.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sprite.name == "Sun" || sprite.name == "SunGlow")
                {
                    Assert.IsFalse(sprite.gameObject.activeSelf, "No sunset over the snow.");
                    continue;
                }
                Color.RGBToHSV(sprite.color, out _, out float saturation, out _);
                Assert.Less(saturation, 0.3f, $"{sprite.name} is still autumn-coloured.");
            }
        }

        [Test]
        public void Chapter5Hill_ViewIsStillAutumn()
        {
            Transform backdrop = Backdrop("Assets/_Game/Scenes/Chapter5.unity");
            var materials = backdrop.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Select(m => m.name).ToList();
            Assert.IsTrue(materials.Contains("ValleyPatchwork"));
            Assert.IsFalse(materials.Any(n => n.StartsWith("Winter_")));
            Assert.IsTrue(backdrop.GetComponentsInChildren<SpriteRenderer>(true).Any(s => s.name == "Sun" && s.gameObject.activeSelf));
        }
    }
}
