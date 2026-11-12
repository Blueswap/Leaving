using System.IO;
using Leaving.Core;
using NUnit.Framework;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>
    /// Every PlayMode test saves to a throwaway file, never the player's save: sleeping or leaving on a train
    /// writes the save, and many tests do both.
    /// </summary>
    [SetUpFixture]
    public class TestSaveFile
    {
        public static string Path => System.IO.Path.Combine(Application.temporaryCachePath, "leaving_test_save.json");

        [OneTimeSetUp]
        public void UseTestFile()
        {
            SaveSystem.PathOverride = Path;
            SaveSystem.Clear();
        }

        [OneTimeTearDown]
        public void RestoreRealFile()
        {
            SaveSystem.Clear();
            if (File.Exists(Path))
                File.Delete(Path);
            SaveSystem.PathOverride = null;
            SaveSystem.Forget();
        }
    }
}
