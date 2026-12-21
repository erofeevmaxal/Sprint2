using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Sprint2.Editor
{
    public static class DesktopBuild
    {
        [MenuItem("Sprint2/Build Windows + Linux")]
        public static void BuildBoth()
        {
            WindowsBuild.Build();
            BuildLinux();
        }

        [MenuItem("Sprint2/Build Linux")]
        public static void BuildLinux()
        {
            BuildPlayer(BuildTarget.StandaloneLinux64, "Builds/Linux/Sprint2.x86_64");
        }

        internal static void BuildPlayer(BuildTarget target, string path, BuildOptions options = BuildOptions.None)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { WindowsBuild.MenuScenePath, WindowsBuild.ScenePath },
                locationPathName = path,
                target = target,
                options = options
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build failed: {report.summary.result}");
        }
    }
}
