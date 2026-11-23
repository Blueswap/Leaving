using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Leaving.Tests
{
    /// <summary>
    /// The valley floor rolls, so everything painted on it has to be set at the height of the ground under it.
    /// The scenes are read as built (these tests cannot call the builder's height function), so the ground is the
    /// valley mesh itself, hit with rays.
    /// </summary>
    [TestFixture("Assets/_Game/Scenes/Chapter1.unity")]
    [TestFixture("Assets/_Game/Scenes/Chapter5.unity")]
    [TestFixture("Assets/_Game/Scenes/MainMenu.unity")]
    public class ValleySceneTests
    {
        /// <summary>
        /// A kind of painted prop and where its foot is, measured from the sprite's transform. Sprites pivot at the
        /// bottom centre. To check another kind of prop, add a line here.
        /// </summary>
        struct Prop
        {
            public string Name;
            /// <summary>Metres from the transform to the foot, given the sprite's vertical scale.</summary>
            public System.Func<float, float> FootAboveTransform;
        }

        // Bushes and hedges are sunk by the fraction of their height that is bare at the bottom of the shape;
        // trunks of trees are drawn a tenth of a metre below the foot to hide their roots.
        const float LeafStart = 0.19f;
        static readonly Prop[] Props =
        {
            new Prop { Name = "Tree", FootAboveTransform = height => 0f },
            new Prop { Name = "TreeTrunk", FootAboveTransform = height => 0.1f },
            new Prop { Name = "SlopeTrunk", FootAboveTransform = height => 0f },
            new Prop { Name = "Hedge", FootAboveTransform = height => LeafStart * height },
            new Prop { Name = "SlopeBush", FootAboveTransform = height => LeafStart * height },
        };

        const float Tolerance = 0.35f;

        readonly string scenePath;
        Scene scene;

        public ValleySceneTests(string scenePath) => this.scenePath = scenePath;

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(scenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        [Test]
        public void PropsStandOnTheValleyFloor()
        {
            MeshFilter valley = SceneTestUtility.Find<MeshFilter>(scene).FirstOrDefault(filter => filter.name == "Valley");
            Assert.IsNotNull(valley, "The scene has no Valley mesh.");
            // Added here only: the scene is closed again without saving.
            var ground = valley.gameObject.AddComponent<MeshCollider>();
            ground.sharedMesh = valley.sharedMesh;
            Bounds area = ground.bounds;
            Transform backdrop = valley.transform.parent;

            var misplaced = new List<string>();
            foreach (Prop prop in Props)
            {
                int checkedCount = 0;
                foreach (SpriteRenderer sprite in SceneTestUtility.Find<SpriteRenderer>(scene).Where(s => s.name == prop.Name && s.transform.IsChildOf(backdrop)))
                {
                    Vector3 position = sprite.transform.position;
                    if (position.x < area.min.x || position.x > area.max.x || position.z < area.min.z || position.z > area.max.z)
                        continue;
                    var ray = new Ray(new Vector3(position.x, area.max.y + 10f, position.z), Vector3.down);
                    if (!ground.Raycast(ray, out RaycastHit hit, area.size.y + 20f))
                        continue;

                    checkedCount++;
                    float foot = position.y + prop.FootAboveTransform(sprite.transform.lossyScale.y);
                    if (Mathf.Abs(foot - hit.point.y) >= Tolerance)
                        misplaced.Add($"{prop.Name} at ({position.x:0.0}, {position.z:0.0}): foot {foot:0.00}, ground {hit.point.y:0.00}");
                }
                Assert.Greater(checkedCount, 0, $"No {prop.Name} found standing on the valley, so nothing was checked.");
            }

            Assert.IsEmpty(misplaced, $"{misplaced.Count} props float or sink:\n{string.Join("\n", misplaced.Take(12))}");
        }
    }
}
