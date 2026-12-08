using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Taken.Editor
{
    // Taken > Build Android AAB   (or: Unity -batchmode -executeMethod Taken.Editor.TakenBuild.BuildAndroid)
    public static class TakenBuild
    {
        const string OutPath = "Builds/Taken.aab";

        [MenuItem("Taken/Build Android AAB")]
        public static void BuildAndroid()
        {
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = OutPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"Taken build: {summary.result}, {summary.totalSize / (1024 * 1024)} MB, {OutPath}");

            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
