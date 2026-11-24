using System;
using System.Linq;
using Sprint2.Presentation.Robots;
using Sprint2.Robots;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrepareRobotSizes
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        foreach (var name in new[] { "Main", "Simulation" })
        {
            var scene = SceneManager.GetSceneByPath(ScenePath(name));
            if (scene.IsValid() && scene.isDirty) throw new InvalidOperationException("Save " + name + " first.");
        }

        int views = 0, bodies = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset.GetComponentsInChildren<RobotIdleView>(true).Length == 0 &&
                asset.GetComponentsInChildren<RobotBodyAuthoring>(true).Length == 0) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Resize(root, ref views, ref bodies);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        foreach (var name in new[] { "Main", "Simulation" })
        {
            var scene = SceneManager.GetSceneByPath(ScenePath(name));
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath(name), OpenSceneMode.Additive);
            try
            {
                foreach (var root in scene.GetRootGameObjects()) Resize(root, ref views, ref bodies);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        AssetDatabase.SaveAssets();
        Sprint2.Editor.ArenaNavigationAssets.Rebuild();
        return $"Saved {views} robot views at scale 1.2, {bodies} bodies with radius 1.1; rebuilt navigation with agent radius 1.3. Includes round prefabs.";
    }

    private static void Resize(GameObject root, ref int views, ref int bodies)
    {
        foreach (var view in root.GetComponentsInChildren<RobotIdleView>(true))
        {
            view.transform.localScale = new Vector3(1.2f, 1.2f, view.transform.localScale.z);
            if (PrefabUtility.IsPartOfPrefabInstance(view.transform))
                PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
            views++;
        }
        foreach (var body in root.GetComponentsInChildren<RobotBodyAuthoring>(true))
        {
            var collider = body.GetComponent<SphereCollider>();
            collider.radius = 1.1f;
            if (PrefabUtility.IsPartOfPrefabInstance(collider))
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            bodies++;
        }
    }

    private static string ScenePath(string name) => "Assets/Game/Scenes/" + name + ".unity";
}
