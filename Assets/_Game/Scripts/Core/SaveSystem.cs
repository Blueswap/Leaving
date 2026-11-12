using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Leaving.Core
{
    /// <summary>What is kept between sessions: finished chapters, the choices that later chapters remember, and where to continue.</summary>
    [Serializable]
    public class SaveData
    {
        public List<string> completedChapters = new List<string>();
        [Tooltip("Yarn variables that were true when a chapter ended, such as $ch1_wants_to_carve.")]
        public List<string> trueFlags = new List<string>();
        [Tooltip("Scene to load on Continue. Empty before anything is finished.")]
        public string continueScene = string.Empty;
    }

    /// <summary>
    /// Saves to one JSON file with JsonUtility, only at chapter boundaries. Tests point it at another file
    /// through <see cref="PathOverride"/> so they never touch the player's save.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "leaving_save.json";

        /// <summary>The chapters in play order, with the names shown on the chapter select screen.</summary>
        public static readonly (string Scene, string Title)[] Chapters =
        {
            ("Prologue", "Prologue"),
            ("Chapter1", "I. The Hill"),
            ("Chapter2", "II. The River"),
            ("Chapter3", "III. The Neighborhood"),
            ("Chapter4", "IV. The House with the Lights"),
            ("Chapter5", "V. The Second Cup"),
            ("Epilogue", "Epilogue")
        };

        public static string PathOverride;
        static SaveData cached;

        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Load()
        {
            if (cached != null)
                return cached;
            try
            {
                cached = File.Exists(FilePath) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"The save file could not be read and was ignored: {exception.Message}");
                cached = null;
            }
            return cached ??= new SaveData();
        }

        public static bool HasProgress => !string.IsNullOrEmpty(Load().continueScene);

        public static bool IsCompleted(string chapter) => Load().completedChapters.Contains(chapter);

        /// <summary>
        /// Records a finished chapter, the flags it leaves true, and the scene to continue from. Flags already
        /// saved stay true: a choice made in Chapter 1 is still remembered after Chapter 3.
        /// </summary>
        public static void RecordChapter(string chapter, IEnumerable<string> trueFlags, string nextScene)
        {
            SaveData data = Load();
            if (!data.completedChapters.Contains(chapter))
                data.completedChapters.Add(chapter);
            foreach (string flag in trueFlags)
                if (!data.trueFlags.Contains(flag))
                    data.trueFlags.Add(flag);
            data.continueScene = nextScene ?? string.Empty;
            Write(data);
        }

        /// <summary>Starts over: forgets every chapter and choice.</summary>
        public static void Clear()
        {
            cached = new SaveData();
            try
            {
                if (File.Exists(FilePath))
                    File.Delete(FilePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"The save file could not be deleted: {exception.Message}");
            }
        }

        /// <summary>Drops the in-memory copy, so the next Load reads the file again.</summary>
        public static void Forget() => cached = null;

        static void Write(SaveData data)
        {
            cached = data;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"The game could not be saved: {exception.Message}");
            }
        }
    }
}
