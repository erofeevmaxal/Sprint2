using UnityEditor;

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
            DesktopBuild.BuildPlayer(BuildTarget.StandaloneWindows64, "Builds/Windows/Sprint2.exe");
        }

        [MenuItem("Sprint2/Build Windows Development")]
        public static void BuildDevelopment()
        {
            DesktopBuild.BuildPlayer(BuildTarget.StandaloneWindows64, "Builds/Sprint2-Debug/Sprint2.exe",
                BuildOptions.Development);
        }
    }
}
