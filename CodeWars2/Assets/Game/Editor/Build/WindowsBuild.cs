using System.IO;
using UnityEditor;
using UnityEngine;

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
            DesktopBuild.BuildPlayer(BuildTarget.StandaloneWindows64, OutputPath("Builds/Windows"));
        }

        [MenuItem("Sprint2/Build Windows Development")]
        public static void BuildDevelopment()
        {
            DesktopBuild.BuildPlayer(BuildTarget.StandaloneWindows64, OutputPath("Builds/Sprint2-Debug"),
                BuildOptions.Development);
        }

        private static string OutputPath(string folder)
        {
            var candidate = folder;
            for (var index = 2; BurstPluginInUse(candidate); index++)
                candidate = $"{folder}-{index}";

            if (candidate != folder)
                Debug.LogWarning($"Sprint2: {folder} занята. Сборка будет сохранена в {candidate}/Sprint2.exe");

            return $"{candidate}/Sprint2.exe";
        }

        private static bool BurstPluginInUse(string folder)
        {
            var plugin = $"{folder}/Sprint2_Data/Plugins/x86_64/lib_burst_generated.dll";
            if (!File.Exists(plugin))
                return false;

            try
            {
                using var file = File.Open(plugin, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                return false;
            }
            catch (IOException)
            {
                return true;
            }
        }
    }
}
