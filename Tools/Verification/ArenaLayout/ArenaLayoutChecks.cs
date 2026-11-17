using System;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ArenaLayoutChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        var roots = scene.GetRootGameObjects();
        var arena = roots.Single(o => o.name == "Arena");
        var walls = arena.GetComponentsInChildren<WallAuthoring>();
        if (walls.Length != 14) throw new Exception("Expected 14 walls.");
        if (walls.Select(w => w.ObjectId).Distinct().Count() != 14) throw new Exception("Duplicate wall IDs.");
        if (walls.Any(w => !PrefabUtility.IsPartOfPrefabInstance(w))) throw new Exception("Wall missing prefab connection.");
        if (roots.Count(o => o.name.StartsWith("ModuleSpawn")) != 4) throw new Exception("Expected 4 module points.");
        if (roots.Count(o => o.name.EndsWith("Poi")) != 5) throw new Exception("Expected 5 POI.");
        var perimeter = arena.transform.Find("Perimeter");
        var mesh = perimeter.GetComponent<MeshFilter>().sharedMesh;
        var vertices = mesh.vertices;
        float min = float.MaxValue, max = 0;
        for (int i = 0; i < vertices.Length; i += 2)
        {
            float width = Vector3.Distance(vertices[i], vertices[i + 1]);
            min = Mathf.Min(min, width); max = Mathf.Max(max, width);
            if (Mathf.Abs(width - 0.7f) > 0.00001f) throw new Exception("Uneven perimeter width.");
        }
        var collider = perimeter.GetComponent<MeshCollider>().sharedMesh;
        if (collider == null) throw new Exception("Missing perimeter collider.");
        if (Mathf.Abs(collider.bounds.size.x - mesh.bounds.size.x) > 0.0001f ||
            Mathf.Abs(collider.bounds.size.y - mesh.bounds.size.y) > 0.0001f)
            throw new Exception("Perimeter collider bounds differ from the visible mesh.");
        var navigation = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(
            "Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset");
        if (navigation == null || navigation.sourceBounds.size.x <= 0) throw new Exception("Missing navigation data.");
        // Refresh GPU buffers after copying serialized mesh data in Edit Mode.
        foreach (var filter in arena.GetComponentsInChildren<MeshFilter>()) filter.sharedMesh.UploadMeshData(false);
        return "PASS: 14 prefab walls with unique IDs, 4 module points, 5 POI; perimeter width " + min + ".." + max + "; collider present. No game started.";
    }
}
