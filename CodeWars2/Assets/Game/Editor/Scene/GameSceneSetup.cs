using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Sprint2.Editor
{
    public static class GameSceneSetup
    {
        [MenuItem("Sprint2/Prepare Programming Scene")]
        public static void Create()
        {
            NativeProgrammingSetup.Create();
            var shell = ProgrammingShellAssets.Create();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.04f, 0.065f);

            PrefabUtility.InstantiatePrefab(shell, scene);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, WindowsBuild.ScenePath);
            ArenaPreviewSetup.Apply();
            SimulationSceneSetup.Apply();
            WindowsBuild.ConfigureScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Saved programming scene, readiness controls and robot simulation subscene.");
        }
    }
}
