using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Sprint2.Editor
{
    public static class WindowsBuild
    {
        public const string ScenePath = "Assets/Game/Scenes/Main.unity";

        [MenuItem("Sprint2/Build Windows")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath, Sprint2.UI.ConnectionMenu.LobbyScenePath },
                locationPathName = "Builds/Windows/Sprint2.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build failed: " + report.summary.result);
        }
    }
}
