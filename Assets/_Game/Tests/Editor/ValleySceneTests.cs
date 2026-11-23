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
            new Prop { Name = "WheatBand", FootAboveTransform = height => 0f },
            new Prop { Name = "Sheaf", FootAboveTransform = height => 0f },
            new Prop { Name = "Bale", FootAboveTransform = height => 0f },
            new Prop { Name = "Haystack", FootAboveTransform = height => 0f },
            new Prop { Name = "Fence", FootAboveTransform = height => 0f },
        };

        /// <summary>
        /// The props scattered over the fields, and the field kinds each may stand on. The builder writes the kind of
        /// ground under a prop into its name (<c>Sheaf_Stubble</c>), because these tests cannot ask the field layout.
        /// </summary>
        static readonly Dictionary<string, string[]> FieldProps = new Dictionary<string, string[]>
        {
            { "WheatBand", new[] { "RipeWheat" } },
            { "Sheaf", new[] { "Stubble" } },
            { "Bale", new[] { "Stubble" } },
            { "Haystack", new[] { "Stubble" } },
            { "Fence", null },
        };

        /// <summary>A sprite is a prop of this name, either exactly or with a field kind after an underscore.</summary>
        static bool IsNamed(string name, string prop) => name == prop || name.StartsWith(prop + "_");

        static string PropName(string name) => name.Split('_')[0];

        List<SpriteRenderer> FieldSprites() =>
            SceneTestUtility.Find<SpriteRenderer>(scene).Where(s => FieldProps.ContainsKey(PropName(s.name)) && s.name.Contains("_")).ToList();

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
                foreach (SpriteRenderer sprite in SceneTestUtility.Find<SpriteRenderer>(scene).Where(s => IsNamed(s.name, prop.Name) && s.transform.IsChildOf(backdrop)))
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

        [Test]
        public void ValleyHasFieldProps()
        {
            List<SpriteRenderer> props = FieldSprites();
            Assert.GreaterOrEqual(props.Count, 150, "Too few props stand in the fields.");
            Assert.IsTrue(props.Any(p => PropName(p.name) == "Haystack"), "No haystack stands in the fields.");
        }

        [Test]
        public void PropsMatchTheirField()
        {
            var wrong = new List<string>();
            foreach (SpriteRenderer prop in FieldSprites())
            {
                string[] parts = prop.name.Split('_');
                string[] allowed = FieldProps[parts[0]];
                if (parts.Length != 2 || allowed != null && !allowed.Contains(parts[1]))
                    wrong.Add($"{prop.name} at ({prop.transform.position.x:0.0}, {prop.transform.position.z:0.0})");
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} props stand on the wrong kind of field:\n{string.Join("\n", wrong.Take(12))}");
        }

        [Test]
        public void NoPropInRiverOrHouseClearing()
        {
            MeshFilter river = SceneTestUtility.Find<MeshFilter>(scene).FirstOrDefault(filter => filter.name == "River");
            Assert.IsNotNull(river, "The scene has no River mesh.");
            // Added here only: the scene is closed again without saving.
            var water = river.gameObject.AddComponent<MeshCollider>();
            water.sharedMesh = river.sharedMesh;
            Transform house = SceneTestUtility.Find<Transform>(scene).FirstOrDefault(t => t.name == "House");
            Assert.IsNotNull(house, "The scene has no House.");

            var wrong = new List<string>();
            foreach (SpriteRenderer prop in FieldSprites())
            {
                Bounds bounds = prop.bounds;
                foreach (float x in new[] { bounds.min.x, bounds.center.x, bounds.max.x })
                {
                    var ray = new Ray(new Vector3(x, bounds.max.y + 50f, prop.transform.position.z), Vector3.down);
                    if (water.Raycast(ray, out _, 200f))
                    {
                        wrong.Add($"{prop.name} at ({x:0.0}, {prop.transform.position.z:0.0}) is in the river");
                        break;
                    }
                }
                // The clearing round the house: 30 m either side of it across the valley, 28 m in depth.
                Vector3 offset = prop.transform.position - house.position;
                if (Mathf.Abs(offset.x) < 30f && Mathf.Abs(offset.z) < 28f)
                    wrong.Add($"{prop.name} at ({prop.transform.position.x:0.0}, {prop.transform.position.z:0.0}) is in the house clearing");
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} props are misplaced:\n{string.Join("\n", wrong.Take(12))}");
        }

        /// <summary>
        /// Sprites are sorted by depth. Two that overlap on screen at the same depth draw in an arbitrary order that
        /// flickers, so no field prop may share a depth with another painted sprite it overlaps.
        /// </summary>
        [Test]
        public void FieldPropsHaveDistinctDepths()
        {
            List<SpriteRenderer> props = FieldSprites();
            Transform valley = SceneTestUtility.Find<MeshFilter>(scene).First(filter => filter.name == "Valley").transform.parent;
            List<SpriteRenderer> others = SceneTestUtility.Find<SpriteRenderer>(scene).Where(s => s.transform.IsChildOf(valley)).ToList();
            var ties = new List<string>();
            foreach (SpriteRenderer prop in props)
            {
                Bounds a = prop.bounds;
                foreach (SpriteRenderer other in others)
                {
                    if (other == prop)
                        continue;
                    Bounds b = other.bounds;
                    if (Mathf.Abs(a.center.z - b.center.z) >= 0.001f)
                        continue;
                    if (a.max.x <= b.min.x || b.max.x <= a.min.x || a.max.y <= b.min.y || b.max.y <= a.min.y)
                        continue;
                    ties.Add($"{prop.name} and {other.name} at z {a.center.z:0.000}");
                }
            }
            Assert.IsEmpty(ties, $"{ties.Count} overlapping sprites share a depth:\n{string.Join("\n", ties.Take(12))}");
        }

        [Test]
        public void FieldPropsAreOpaque()
        {
            List<string> clear = FieldSprites().Where(p => p.color.a < 1f).Select(p => $"{p.name} alpha {p.color.a:0.00}").ToList();
            Assert.IsEmpty(clear, string.Join("\n", clear.Take(12)));
        }
    }
}
