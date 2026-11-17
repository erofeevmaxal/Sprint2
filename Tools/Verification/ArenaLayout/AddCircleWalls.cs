using System;
using System.Linq;
using Sprint2.WorldObjects.Walls;
using Sprint2.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AddCircleWalls
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/WorldObjects/Walls/Prefabs/CircleWall.prefab");
        var walls = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<WallAuthoring>()).ToArray();
        int nextId = walls.Max(w => w.ObjectId) + 1;
        foreach (int side in new[] { -1, 1 })
        {
            string name = side < 0 ? "WestCircle" : "EastCircle";
            if (scene.GetRootGameObjects().Any(o => o.name == name)) continue;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;
            instance.transform.position = new Vector3(side * 8, 4, 0.1f);
            instance.GetComponent<WallAuthoring>().ObjectId = nextId++;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<WallAuthoring>());
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        ArenaNavigationAssets.Rebuild();
        AssetDatabase.SaveAssets();
        return "Saved two CircleWall prefab instances at (-8, 4) and (8, 4), with unique IDs; rebuilt navigation. No game started.";
    }
}
