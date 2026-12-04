using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Records the whole game being played by the Autopilot: Leaving > Record > Autoplay opens the main menu, enters
    /// play mode with the autopilot on, and records the Game view and the game's sound to an MP4 in Recordings/
    /// (ignored by git) until the autopilot reaches the title screen again and leaves play mode.
    /// Leaving > Record > Autoplay (no video) runs the same playthrough without recording, as a smoke test.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoplayRecorder
    {
        const string RecordFlag = "Leaving.Autopilot.Record";
        static RecorderController controller;

        static AutoplayRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Leaving/Record/Autoplay (record video)")]
        static void RecordAutoplay() => Begin(true);

        [MenuItem("Leaving/Record/Autoplay (no video)")]
        static void Autoplay() => Begin(false);

        [MenuItem("Leaving/Record/Stop")]
        static void Stop()
        {
            if (EditorApplication.isPlaying)
                EditorApplication.ExitPlaymode();
        }

        public static void Begin(bool record)
        {
            if (EditorApplication.isPlaying)
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            SessionState.SetBool(Autopilot.Autopilot.SessionFlag, true);
            SessionState.SetBool(RecordFlag, record);
            EditorSceneManager.OpenScene($"{SceneKit.Root}/Scenes/MainMenu.unity");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RecordFlag, false))
                StartRecording();
            else if (change == PlayModeStateChange.ExitingPlayMode)
            {
                if (controller != null && controller.IsRecording())
                    controller.StopRecording();
                controller = null;
                SessionState.SetBool(Autopilot.Autopilot.SessionFlag, false);
                SessionState.SetBool(RecordFlag, false);
            }
        }

        static void StartRecording()
        {
            Directory.CreateDirectory("Recordings");
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Leaving playthrough";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            movie.CaptureAudio = true;
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.OutputFile = Path.GetFullPath($"Recordings/Leaving_playthrough_{DateTime.Now:yyyyMMdd_HHmm}");
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = 30f;
            settings.CapFrameRate = true;

            controller = new RecorderController(settings);
            controller.PrepareRecording();
            controller.StartRecording();
            Debug.Log($"Recording the playthrough to {movie.OutputFile}.mp4");
        }
    }
}
