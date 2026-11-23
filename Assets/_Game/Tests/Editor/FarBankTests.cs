using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Leaving.Tests
{
    /// <summary>
    /// The far banks and fields beyond in Chapters 2, 4 and 5 are the same patchwork as the Chapter 1 valley, with
    /// sheaves and bales standing on them. The scenes are read as built: a bank is any cube named FarBank or
    /// FieldBeyond, and its props are the field sprites standing over its top.
    /// </summary>
    [TestFixture("Assets/_Game/Scenes/Chapter2.unity", 3)]
    [TestFixture("Assets/_Game/Scenes/Chapter4.unity", 3)]
    [TestFixture("Assets/_Game/Scenes/Chapter5.unity", 1)]
    public class FarBankTests
    {
        const float Tolerance = 0.35f;
        const int MinimumProps = 8;

        readonly string scenePath;
        readonly int expectedBanks;
        Scene scene;

        public FarBankTests(string scenePath, int expectedBanks)
        {
            this.scenePath = scenePath;
            this.expectedBanks = expectedBanks;
        }

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(scenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        List<MeshRenderer> Banks() =>
            SceneTestUtility.Find<MeshRenderer>(scene).Where(r => r.name == "FarBank" || r.name == "FieldBeyond").ToList();

        static bool IsFieldProp(SpriteRenderer sprite) => sprite.name.StartsWith("Sheaf_") || sprite.name.StartsWith("Bale_");

        /// <summary>The props standing over a bank's top: field sprites within its footprint, under the same scenery.</summary>
        static List<SpriteRenderer> PropsOn(MeshRenderer bank)
        {
            Bounds top = bank.bounds;
            return bank.transform.parent.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(s => IsFieldProp(s) && s.transform.position.x >= top.min.x && s.transform.position.x <= top.max.x
                            && s.transform.position.z >= top.min.z && s.transform.position.z <= top.max.z)
                .ToList();
        }

        [Test]
        public void BanksUseThePatchworkAndCarryProps()
        {
            List<MeshRenderer> banks = Banks();
            Assert.AreEqual(expectedBanks, banks.Count, "Unexpected number of far banks.");
            foreach (MeshRenderer bank in banks)
            {
                Assert.AreEqual("ValleyPatchwork", bank.sharedMaterial.name, $"{bank.name} is not the field patchwork.");
                int count = PropsOn(bank).Count;
                // The stone-skipping stage's strip of bank has no stubble under it, so it carries no props.
                if (bank.transform.parent.name == "Stage")
                {
                    Assert.AreEqual(0, count, $"{bank.name} on the stage has props with no stubble under it.");
                    continue;
                }
                Assert.GreaterOrEqual(count, MinimumProps, $"{bank.name} under {bank.transform.parent.parent.name} has {count} props.");
                Assert.LessOrEqual(count, 150, $"{bank.name} has too many props.");
            }
        }

        [Test]
        public void BankPropsAreSheavesAndBalesOnTheBankTop()
        {
            var wrong = new List<string>();
            foreach (MeshRenderer bank in Banks())
            {
                float top = bank.bounds.max.y;
                foreach (SpriteRenderer prop in PropsOn(bank))
                    if (Mathf.Abs(prop.transform.position.y - top) >= Tolerance)
                        wrong.Add($"{prop.name} foot {prop.transform.position.y:0.00}, bank top {top:0.00}");
                foreach (SpriteRenderer sprite in bank.transform.parent.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sprite.name.StartsWith("WheatBand") || sprite.name.StartsWith("Haystack") || sprite.name.StartsWith("Fence"))
                        wrong.Add($"{sprite.name} stands on a far bank");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong.Take(12)));
        }

        [Test]
        public void BankPropsAreOpaqueAndKeepClearOfTrees()
        {
            var wrong = new List<string>();
            foreach (MeshRenderer bank in Banks())
            {
                List<SpriteRenderer> trunks = bank.transform.parent.GetComponentsInChildren<SpriteRenderer>(true).Where(s => s.name.EndsWith("Trunk")).ToList();
                foreach (SpriteRenderer prop in PropsOn(bank))
                {
                    if (prop.color.a < 1f)
                        wrong.Add($"{prop.name} alpha {prop.color.a:0.00}");
                    foreach (SpriteRenderer trunk in trunks)
                        if (Mathf.Abs(prop.transform.position.x - trunk.transform.position.x) < 2.9f && Mathf.Abs(prop.transform.position.z - trunk.transform.position.z) < 2.9f)
                            wrong.Add($"{prop.name} stands on a tree trunk at ({trunk.transform.position.x:0.0}, {trunk.transform.position.z:0.0})");
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong.Take(12)));
        }

        /// <summary>Two overlapping painted sprites at the same depth draw in an arbitrary, flickering order.</summary>
        [Test]
        public void BankPropsHaveDistinctDepths()
        {
            var ties = new List<string>();
            foreach (MeshRenderer bank in Banks())
            {
                List<SpriteRenderer> all = bank.transform.parent.GetComponentsInChildren<SpriteRenderer>(true).ToList();
                foreach (SpriteRenderer prop in PropsOn(bank))
                {
                    Bounds a = prop.bounds;
                    foreach (SpriteRenderer other in all)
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
            }
            Assert.IsEmpty(ties, $"{ties.Count} overlapping sprites share a depth:\n{string.Join("\n", ties.Take(12))}");
        }
    }
}
