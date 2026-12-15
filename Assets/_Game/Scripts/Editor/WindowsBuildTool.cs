#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HealthFiles.Editor
{
    /// <summary>
    /// Builds the standalone Windows x64 executable of The Health Files: Case Zero.
    /// </summary>
    public static class WindowsBuildTool
    {
        private const string BuildOutputPath = "Builds/Windows/TheHealthFiles-CaseZero.exe";
        private static readonly string[] Scenes = { "Assets/_Game/Scenes/OfficeScene.unity" };

        [MenuItem("HealthFiles/Build Windows (x64)", priority = 100)]
        public static void BuildWindowsMenu()
        {
            BuildWindows(interactive: true);
        }

        public static void BuildWindowsBatch()
        {
            bool ok = BuildWindows(interactive: false);
            if (!ok)
            {
                EditorApplication.Exit(1);
            }
        }

        private static bool BuildWindows(bool interactive)
        {
            string fullOutputPath = Path.GetFullPath(BuildOutputPath);
            string outputDir = Path.GetDirectoryName(fullOutputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = BuildOutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[Build] Starting Windows x64 build -> {fullOutputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double mb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[Build] Succeeded in {summary.totalTime.TotalSeconds:F1}s ({mb:F1} MB) -> {fullOutputPath}");
                if (interactive)
                {
                    EditorUtility.RevealInFinder(fullOutputPath);
                }
                return true;
            }

            Debug.LogError($"[Build] Failed: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
            return false;
        }
    }
}
#endif
