using System.Collections;
using System.Collections.Generic;
using Leaving.Minigames.StoneSkipping;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    public class StoneFlightTests
    {
        GameObject root;
        StoneFlight flight;
        Transform stone;

        [SetUp]
        public void Build()
        {
            root = new GameObject("FlightTest");
            root.SetActive(false);
            stone = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            stone.SetParent(root.transform);
            var splash = new GameObject("Splash").AddComponent<ParticleSystem>();
            splash.transform.SetParent(root.transform);
            flight = root.AddComponent<StoneFlight>();
            SetField(flight, "stone", stone);
            SetField(flight, "splash", splash);
            SetField(flight, "waterY", 0f);
            SetField(flight, "flightZ", 4.5f);
            root.SetActive(true);
        }

        [TearDown]
        public void Destroy() => Object.Destroy(root);

        [UnityTest]
        public IEnumerator Fly_TouchesTheWaterOncePerArc_AndEndsAtTheStop()
        {
            var config = StoneSkippingConfig.CreateChapter2();
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, new List<Obstacle>(), 0f);
            var touches = new List<Vector3>();
            flight.Touched += touches.Add;

            yield return flight.Fly(result, 100f);

            Assert.AreEqual(5, touches.Count);
            for (int i = 0; i < touches.Count; i++)
            {
                Assert.AreEqual(100f + result.Arcs[i].EndX, touches[i].x, 1e-3f);
                Assert.AreEqual(0f, touches[i].y, 1e-3f);
                Assert.AreEqual(4.5f, touches[i].z, 1e-3f);
            }
            Assert.IsFalse(flight.Flying);
            Assert.IsFalse(stone.gameObject.activeSelf, "The stone is hidden once it has sunk.");
            Object.DestroyImmediate(config);
        }

        [UnityTest]
        public IEnumerator Fly_AKnockedStone_StopsMidArc()
        {
            var config = StoneSkippingConfig.CreateChapter2();
            ThrowResult result = StonePath.Resolve(0.7f, 15f, config, new List<Obstacle> { Obstacle.Branch(7.4f, 0.18f, 0.09f) }, 0f);
            Assume.That(result.End, Is.EqualTo(ThrowEnd.Branch));
            var touches = new List<Vector3>();
            flight.Touched += touches.Add;

            yield return flight.Fly(result, 0f);

            Assert.AreEqual(3, touches.Count, "Three touches before the branch.");
            Object.DestroyImmediate(config);
        }

        [UnityTest]
        public IEnumerator Fly_ZeroArcs_DropsAndFinishes()
        {
            var config = StoneSkippingConfig.CreateChapter2();
            ThrowResult result = StonePath.Resolve(0f, 15f, config, new List<Obstacle>(), 0f);
            yield return flight.Fly(result, 0f);
            Assert.IsFalse(flight.Flying);
            Object.DestroyImmediate(config);
        }
    }
}
