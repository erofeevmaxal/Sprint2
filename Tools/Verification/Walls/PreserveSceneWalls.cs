using System;
using System.Linq;
using Sprint2.Editor;
using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PreserveSceneWalls
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        var arena = scene.GetRootGameObjects().Single(root => root.name == "Arena");
        // These two prefab children were already removed in the original scene.
        foreach (var wall in arena.GetComponentsInChildren<WallAuthoring>().ToArray())
            if (wall.name == "NorthCenter" || wall.name == "SouthCenter") UnityEngine.Object.DestroyImmediate(wall.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        ArenaNavigationAssets.Rebuild();
        return "Preserved the original scene removal of NorthCenter/SouthCenter. Six original walls and nine added figures remain.";
    }
}
