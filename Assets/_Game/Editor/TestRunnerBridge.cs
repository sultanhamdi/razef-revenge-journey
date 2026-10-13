using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>
    /// Runs EditMode tests synchronously inside the open Editor and writes a summary to
    /// <see cref="ResultPath"/>, so tests can be driven through Unity MCP while batchmode is unavailable.
    /// </summary>
    public static class TestRunnerBridge
    {
        public const string ResultPath = "Temp/razef-test-results.txt";

        [MenuItem("Razef/Run EditMode Tests")]
        static void RunAllMenu() => RunEditMode("");

        public static void RunEditMode(string filter)
        {
            // The Test Runner shows a modal "Scene(s) Have Been Modified" dialog for dirty scenes, which blocks the
            // Editor (and every MCP call) until someone clicks it. Refuse instead and report.
            var dirty = new System.Collections.Generic.List<string>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (scene.isDirty) dirty.Add(string.IsNullOrEmpty(scene.path) ? "(untitled)" : scene.path);
            }
            if (dirty.Count > 0)
            {
                File.WriteAllText(ResultPath, $"RESULT: FAIL 0/0 — unsaved scenes, save or revert first: {string.Join(", ", dirty)}\n");
                return;
            }

            File.WriteAllText(ResultPath, "RESULT: RUNNING\n");
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new ResultWriter(api));

            var testFilter = new Filter { testMode = TestMode.EditMode };
            if (!string.IsNullOrEmpty(filter)) testFilter.groupNames = new[] { "^" + Regex.Escape(filter) };
            api.Execute(new ExecutionSettings(testFilter) { runSynchronously = true });
        }

        class ResultWriter : ICallbacks
        {
            readonly TestRunnerApi api;

            public ResultWriter(TestRunnerApi api) { this.api = api; }

            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                int total = result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount;
                bool passed = result.FailCount == 0 && total > 0;
                var sb = new StringBuilder();
                sb.AppendLine($"RESULT: {(passed ? "PASS" : "FAIL")} {result.PassCount}/{total}");
                AppendFailures(result, sb);
                File.WriteAllText(ResultPath, sb.ToString());
                api.UnregisterCallbacks(this);
            }

            static void AppendFailures(ITestResultAdaptor r, StringBuilder sb)
            {
                if (r.HasChildren)
                {
                    foreach (var child in r.Children) AppendFailures(child, sb);
                }
                else if (r.TestStatus == TestStatus.Failed)
                {
                    sb.AppendLine($"FAIL {r.FullName}: {r.Message?.Replace('\n', ' ').Trim()}");
                }
            }
        }
    }
}
