using System.Linq;
using Sprint2.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyFixes10Arena
{
    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity");
        var cover = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Dividers/Prefabs/ArenaCover.prefab");
        foreach (int side in new[] { -1, 1 })
        {
            var gate = GameObject.Find(side < 0 ? "NorthGate" : "SouthGate").transform;
            gate.position = new Vector3(side * 10.6f, -side * 7.94f, 0.1f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gate);

            string name = side < 0 ? "BlueCrossWall" : "RedCrossWall";
            var wall = GameObject.Find(name) ?? (GameObject)PrefabUtility.InstantiatePrefab(cover, scene);
            wall.name = name;
            wall.transform.position = new Vector3(side * 7.3f, -side * 0.45f, 0.1f);
            wall.transform.localScale = new Vector3(6.4f / 8.5f, 1, 1);
            PrefabUtility.RecordPrefabInstancePropertyModifications(wall);
            PrefabUtility.RecordPrefabInstancePropertyModifications(wall.transform);
        }
        EditorSceneManager.SaveScene(scene);
        ArenaNavigationAssets.Rebuild();
        return "Saved gates, cross walls and navigation";
    }
}
