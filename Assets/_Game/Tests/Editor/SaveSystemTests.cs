using System.IO;
using Leaving.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Leaving.Tests
{
    /// <summary>What the save keeps between sessions, written to a throwaway file.</summary>
    public class SaveSystemTests
    {
        string path;

        [SetUp]
        public void UseTestFile()
        {
            path = Path.Combine(Application.temporaryCachePath, "leaving_edit_test_save.json");
            SaveSystem.PathOverride = path;
            SaveSystem.Clear();
        }

        [TearDown]
        public void RestoreRealFile()
        {
            SaveSystem.Clear();
            SaveSystem.PathOverride = null;
            SaveSystem.Forget();
        }

        [Test]
        public void NewSave_HasNoProgress()
        {
            Assert.IsFalse(SaveSystem.HasProgress);
            Assert.IsEmpty(SaveSystem.Load().completedChapters);
        }

        [Test]
        public void RecordChapter_IsReadBackFromTheFile()
        {
            SaveSystem.RecordChapter("Chapter1", new[] { "$ch1_wants_to_carve" }, "Chapter2");
            SaveSystem.Forget();

            SaveData data = SaveSystem.Load();
            Assert.IsTrue(SaveSystem.IsCompleted("Chapter1"));
            CollectionAssert.Contains(data.trueFlags, "$ch1_wants_to_carve");
            Assert.AreEqual("Chapter2", data.continueScene);
            Assert.IsTrue(SaveSystem.HasProgress);
        }

        [Test]
        public void LaterChapters_KeepEarlierChoices_AndMoveContinueOn()
        {
            SaveSystem.RecordChapter("Chapter1", new[] { "$ch1_almost_stayed_home" }, "Chapter2");
            SaveSystem.RecordChapter("Chapter2", new string[0], "Chapter3");
            SaveSystem.RecordChapter("Chapter2", new string[0], "Chapter3");

            SaveData data = SaveSystem.Load();
            CollectionAssert.AreEqual(new[] { "Chapter1", "Chapter2" }, data.completedChapters, "A chapter is listed once.");
            CollectionAssert.Contains(data.trueFlags, "$ch1_almost_stayed_home");
            Assert.AreEqual("Chapter3", data.continueScene);
        }

        [Test]
        public void Clear_ForgetsEverything()
        {
            SaveSystem.RecordChapter("Chapter1", new[] { "$ch1_wants_to_carve" }, "Chapter2");
            SaveSystem.Clear();
            SaveSystem.Forget();
            Assert.IsFalse(SaveSystem.HasProgress);
            Assert.IsFalse(File.Exists(path));
        }

        [Test]
        public void ABrokenFile_IsIgnored()
        {
            File.WriteAllText(path, "{ not json");
            SaveSystem.Forget();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be read"));
            Assert.IsFalse(SaveSystem.HasProgress);
        }

        [TestCase("$ch1_wants_to_carve", 5, true)]
        [TestCase("$ch1_wants_to_carve", 1, false)]
        [TestCase("$ch3_done", 3, false)]
        [TestCase("$ch3_done", 4, true)]
        [TestCase("$chapter_finished", 5, false)]
        [TestCase("$minigame_won", 5, false)]
        public void OnlyEarlierChaptersChoices_AreRestored(string flag, int chapter, bool restored)
        {
            Assert.AreEqual(restored, Leaving.Dialogue.DialogueBridge.ShouldRestore(flag, chapter));
        }

        [TestCase("Prologue", 0)]
        [TestCase("Chapter4", 4)]
        [TestCase("Epilogue", 6)]
        public void ChapterNumbers_FollowPlayOrder(string id, int number)
        {
            Assert.AreEqual(number, Leaving.Dialogue.DialogueBridge.ChapterNumber(id));
        }

        [Test]
        public void Chapters_ListEverySceneInPlayOrder()
        {
            CollectionAssert.AreEqual(new[] { "Prologue", "Chapter1", "Chapter2", "Chapter3", "Chapter4", "Chapter5", "Epilogue" },
                System.Array.ConvertAll(SaveSystem.Chapters, chapter => chapter.Scene));
        }
    }
}
