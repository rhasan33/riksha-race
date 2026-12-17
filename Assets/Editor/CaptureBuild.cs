using UnityEditor;
using UnityEngine;

namespace RikshaRace.EditorTools
{
    // Temporary: builds a macOS player used only to capture screenshots.
    public static class CaptureBuild
    {
        public static void Run()
        {
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = System.Environment.GetEnvironmentVariable("CAPTURE_OUT"),
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            });
            Debug.Log($"Capture build {report.summary.result}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
