using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Sprint2.Editor
{
    public static class WindowsBuild
    {
        public const string MenuScenePath = "Assets/Game/Scenes/StartMenu.unity";
        public const string ScenePath = "Assets/Game/Scenes/Main.unity";

        public static void ConfigureScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        [MenuItem("Sprint2/Build Windows")]
        public static void Build()
        {
            BuildPlayer("Builds/Windows", BuildOptions.None);
        }

        [MenuItem("Sprint2/Build Windows Development")]
        public static void BuildDevelopment()
        {
            BuildPlayer("Builds/Sprint2-Debug", BuildOptions.Development);
        }

        private static void BuildPlayer(string folder, BuildOptions options)
        {
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MenuScenePath, ScenePath },
                locationPathName = Path.Combine(folder, "Sprint2.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = options
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build failed: " + report.summary.result);
        }
    }
}
