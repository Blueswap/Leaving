using System.Collections.Generic;
using Leaving.Player;
using Leaving.World;
using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace Leaving.Tests
{
    /// <summary>Structure of the generated chapter scenes that are made of areas.</summary>
    [TestFixture("Assets/_Game/Scenes/Chapter2.unity")]
    [TestFixture("Assets/_Game/Scenes/Chapter3.unity")]
    public class ChapterSceneTests
    {
        readonly string scenePath;
        Scene scene;

        public ChapterSceneTests(string scenePath) => this.scenePath = scenePath;

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(scenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        AreaManager Manager()
        {
            List<AreaManager> managers = SceneTestUtility.Find<AreaManager>(scene);
            Assert.AreEqual(1, managers.Count, "A chapter scene has exactly one AreaManager.");
            return managers[0];
        }

        [Test]
        public void Scene_HasThreeAreasAndAStart()
        {
            AreaManager manager = Manager();
            Assert.AreEqual(3, SceneTestUtility.Find<Area>(scene).Count);
            Assert.AreEqual(3, manager.Areas.Count);
            Assert.IsNotNull(manager.StartArea);
            CollectionAssert.Contains(manager.Areas, manager.StartArea);
            foreach (Area area in manager.Areas)
                Assert.Less(area.MinX, area.MaxX, $"{area.name} has no width.");
        }

        [Test]
        public void Exits_ArriveInsideTheirTarget()
        {
            List<AreaExit> exits = SceneTestUtility.Find<AreaExit>(scene);
            Assert.IsNotEmpty(exits);
            foreach (AreaExit exit in exits)
            {
                Assert.IsNotNull(exit.Target, $"{exit.name} has no target.");
                Assert.AreNotSame(exit.GetComponentInParent<Area>(true), exit.Target, $"{exit.name} leads to its own area.");
                Assert.GreaterOrEqual(exit.ArrivalX, exit.Target.MinX, $"{exit.name} arrives left of {exit.Target.name}.");
                Assert.LessOrEqual(exit.ArrivalX, exit.Target.MaxX, $"{exit.name} arrives right of {exit.Target.name}.");
            }
        }

        [Test]
        public void EveryArea_IsReachableFromTheStart()
        {
            AreaManager manager = Manager();
            HashSet<Area> reached = ReachableFrom(manager.StartArea);
            foreach (Area area in manager.Areas)
                Assert.IsTrue(reached.Contains(area), $"{area.name} cannot be reached from {manager.StartArea.name}.");
        }

        [Test]
        public void EveryArea_LeadsBackToTheStart()
        {
            AreaManager manager = Manager();
            foreach (Area area in manager.Areas)
                Assert.IsTrue(ReachableFrom(area).Contains(manager.StartArea), $"There is no way back from {area.name}.");
        }

        [Test]
        public void Interactables_StandInsideTheirArea()
        {
            foreach (Interactable interactable in SceneTestUtility.Find<Interactable>(scene))
            {
                Area area = interactable.GetComponentInParent<Area>(true);
                Assert.IsNotNull(area, $"{interactable.name} is not inside an area.");
                float x = interactable.transform.position.x;
                // The player can stand anywhere in the area; the interactable must be within reach of some such spot.
                Assert.GreaterOrEqual(x + interactable.Radius, area.MinX, $"{interactable.name} is out of reach, left of {area.name}.");
                Assert.LessOrEqual(x - interactable.Radius, area.MaxX, $"{interactable.name} is out of reach, right of {area.name}.");
            }
        }

        /// <summary>Every area that can be walked to from one area by following exits, itself included.</summary>
        static HashSet<Area> ReachableFrom(Area start)
        {
            var reached = new HashSet<Area> { start };
            var queue = new Queue<Area>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                foreach (AreaExit exit in queue.Dequeue().GetComponentsInChildren<AreaExit>(true))
                    if (exit.Target != null && reached.Add(exit.Target))
                        queue.Enqueue(exit.Target);
            }
            return reached;
        }
    }
}
