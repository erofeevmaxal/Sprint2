using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Sprint2.Editor
{
    public static class StartMenuSceneSetup
    {
        [MenuItem("Sprint2/Prepare Start Menu")]
        public static void Create()
        {
            var prefab = StartMenuPrefab.Create();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = StartMenuAssets.Background;

            PrefabUtility.InstantiatePrefab(prefab, scene);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, WindowsBuild.MenuScenePath);
            WindowsBuild.ConfigureScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Paints start menu saved. Multiplayer UI is awaiting networking implementation.");
        }
    }
}
