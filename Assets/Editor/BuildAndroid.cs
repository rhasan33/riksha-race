using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RikshaRace.EditorTools
{
    /// <summary>
    /// Builds the Android APK to Builds/riksha-race.apk. Batch mode:
    /// -executeMethod RikshaRace.EditorTools.BuildAndroid.Run
    /// </summary>
    public static class BuildAndroid
    {
        public const string Output = "Builds/riksha-race.apk";

        [MenuItem("Riksha Race/Build Android APK")]
        public static void Run()
        {
            if (!File.Exists(ProjectSetup.ScenePath)) ProjectSetup.Run();
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            Debug.Log($"Android build {report.summary.result}: {report.summary.totalSize / (1024 * 1024)} MB at {Output}");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
