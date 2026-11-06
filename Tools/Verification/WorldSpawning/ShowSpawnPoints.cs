using System.Linq;
using Sprint2.Arena.Spawning;
using Unity.Scenes;
using Unity.Scenes.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ShowSpawnPoints
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        const string path = "Assets/Game/Scenes/WorldObjects.unity";
        var main = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
        var subScene = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SubScene>())
            .Single(value => value.SceneAsset != null && AssetDatabase.GetAssetPath(value.SceneAsset) == path);
        if (!subScene.IsLoaded) SubSceneUtility.EditScene(subScene);

        var scene = subScene.EditingScene;
        var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
        if (points.Length != 7 || !scene.isSubScene) throw new System.Exception("Expected seven points in the editable WorldObjects SubScene.");
        SceneManager.SetActiveScene(scene);

        GizmoUtility.SetGizmoEnabled(typeof(SpawnPointAuthoring), true);
        var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.drawGizmos = true;
        view.in2DMode = true;
        view.LookAt(Vector3.zero, Quaternion.identity, 28, true, true);
        Selection.activeGameObject = points.Single(point => point.name == "CenterPoi").gameObject;
        view.Focus();
        view.Repaint();
        SceneView.RepaintAll();

        return "WorldObjects is open for editing: seven prefab spawn points in the buildings SubScene, Scene View gizmos enabled, center point selected. Existing scene edits were not saved or discarded.";
    }
}
