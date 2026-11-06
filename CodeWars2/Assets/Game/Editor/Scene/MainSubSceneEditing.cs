using Unity.Scenes;
using Unity.Scenes.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    [InitializeOnLoad]
    internal static class MainSubSceneEditing
    {
        static MainSubSceneEditing()
        {
            if (Application.isBatchMode) return;

            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += OpenMainSubScenes;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == WindowsBuild.ScenePath && mode != OpenSceneMode.AdditiveWithoutLoading)
                EditorApplication.delayCall += OpenMainSubScenes;
        }

        private static void OpenMainSubScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var main = SceneManager.GetSceneByPath(WindowsBuild.ScenePath);
            if (!main.isLoaded) return;

            foreach (var root in main.GetRootGameObjects())
            {
                foreach (var subScene in root.GetComponentsInChildren<SubScene>())
                    SubSceneUtility.EditScene(subScene);
            }
        }
    }
}
