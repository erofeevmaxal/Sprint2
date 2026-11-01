using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class ArenaPreviewSetup
    {
        private const string ArenaPath = "Assets/Game/Arena/Assets/Arena.prefab";
        private const string DisplayCameraPath = "Assets/Game/Presentation/Simulation/Prefabs/DisplayCamera.prefab";

        [MenuItem("Sprint2/Prepare Arena Preview")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Prepare the arena outside Play Mode.");

            var scene = SceneManager.GetActiveScene();
            if (scene.path != WindowsBuild.ScenePath)
                throw new System.InvalidOperationException("Open Main before preparing the arena.");

            Directory.CreateDirectory(RobotIdleAssets.PrefabFolder);
            AssetDatabase.Refresh();

            var blue = RobotIdleAssets.Create("Blue");
            var red = RobotIdleAssets.Create("Red");
            var bases = PlayerBaseAssets.Create(blue, red);

            EnsureInstance(scene, AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPath));
            EnsureInstance(scene, bases);
            EnsureInstance(scene, AssetDatabase.LoadAssetAtPath<GameObject>(DisplayCameraPath));

            var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>())
                .Single(component => component.CompareTag("MainCamera"));
            camera.transform.position = new Vector3(0, 0, -50);
            camera.orthographic = true;
            camera.orthographicSize = 15.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.085f, 0.11f, 0.12f);
            camera.targetTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>(ArenaViewportAssets.TexturePath);

            UpdateViewport();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureInstance(Scene scene, GameObject prefab)
        {
            if (scene.GetRootGameObjects().All(root => root.name != prefab.name))
                PrefabUtility.InstantiatePrefab(prefab, scene);
        }

        [MenuItem("Sprint2/Update Arena Viewport")]
        public static void UpdateViewport()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Update the viewport outside Play Mode.");

            var root = PrefabUtility.LoadPrefabContents(ProgrammingShellAssets.PrefabPath);
            try
            {
                var panel = root.GetComponent<Sprint2.Programming.MatchViewLayout>().SimulationPanel;
                if (panel.Find("ArenaViewport") == null)
                    ArenaViewportAssets.Create(panel);

                ArenaViewportAssets.ConfigureNavigation(
                    panel.Find("ArenaViewport/ArenaImage").GetComponent<UnityEngine.UI.RawImage>());

                root.GetComponent<Canvas>().pixelPerfect = true;
                PrefabUtility.SaveAsPrefabAsset(root, ProgrammingShellAssets.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
