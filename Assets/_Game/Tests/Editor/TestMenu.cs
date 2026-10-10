using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>
    /// Runs the project's tests from the menu and writes a summary to Library/LeavingTestResults.txt,
    /// so a run can be started and read without the Test Runner window.
    /// </summary>
    public static class TestMenu
    {
        public const string ResultPath = "Library/LeavingTestResults.txt";

        static TestRunnerApi api;

        // Registered on every domain load: a PlayMode run reloads the domain before it finishes.
        [InitializeOnLoadMethod]
        static void Register()
        {
            api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks());
        }

        [MenuItem("Leaving/Tests/Run EditMode")]
        public static void RunEditMode() => Run(TestMode.EditMode, "Leaving.Tests.Editor");

        [MenuItem("Leaving/Tests/Run PlayMode")]
        public static void RunPlayMode() => Run(TestMode.PlayMode, "Leaving.Tests.Play");

        static void Run(TestMode mode, string assembly)
        {
            File.WriteAllText(ResultPath, $"RUNNING {assembly}\n");
            api.Execute(new ExecutionSettings(new Filter { testMode = mode, assemblyNames = new[] { assembly } }));
        }

        class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                var text = new StringBuilder();
                text.AppendLine($"FINISHED passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount}");
                AppendFailures(result, text);
                File.WriteAllText(ResultPath, text.ToString());
                Debug.Log(text.ToString());
            }

            static void AppendFailures(ITestResultAdaptor result, StringBuilder text)
            {
                if (result.HasChildren)
                {
                    foreach (ITestResultAdaptor child in result.Children)
                        AppendFailures(child, text);
                    return;
                }
                if (result.TestStatus == TestStatus.Failed)
                    text.AppendLine($"FAIL {result.FullName}: {result.Message}");
            }
        }
    }
}
