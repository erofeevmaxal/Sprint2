using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Spawning;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PreparePainterNavigation
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        const string folder = "Assets/Game/Robots/Navigation/Assets/";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool loaded = scene.IsValid() && scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var arena = scene.GetRootGameObjects().Single(item => item.name == "Arena");
        var sources = new List<NavMeshBuildSource>();
        var temporary = new List<Mesh>();
        var floor = arena.GetComponentsInChildren<MeshFilter>().Single(item => item.name == "Floor");
        AddMesh(floor, 0, 0, sources, temporary);
        foreach (var wall in arena.GetComponentsInChildren<ArenaCollisionAuthoring>())
            AddMesh(wall.GetComponent<MeshFilter>(), 0.2f, 1, sources, temporary);

        float multiplier = AssetDatabase.LoadAssetAtPath<StartingSpawnSystemConfig>(
            "Assets/Game/Arena/Spawning/Configuration/StartingSpawnSystemConfig.asset").SizeMultiplier;
        var defaultPool = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>("Assets/Game/Arena/Spawning/Pools/DefaultSpawnPool.asset");
        foreach (var point in scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<SpawnPointAuthoring>()))
        {
            if (point.Type == WorldObjectType.MovablePoi || point.Type == WorldObjectType.Module) continue;
            var pool = point.Pool != null ? point.Pool : defaultPool;
            float radius = pool.Prefabs.Where(item => item.GetComponent<WorldObjectAuthoring>().Type == point.Type)
                .Select(item => item.GetComponent<WorldObjectAuthoring>().Radius * item.transform.localScale.x * multiplier).DefaultIfEmpty(0).Max();
            // Reserve the full physical footprint of any stationary object from this pool.
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                transform = Matrix4x4.TRS(SmoothNavigationPath.ToNav(point.transform.position), Quaternion.identity, Vector3.one),
                size = new Vector3(radius * 2, 4, radius * 2),
                area = 1
            });
        }
        var settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = 0.65f;
        settings.agentHeight = 1;
        settings.agentClimb = 0.05f;
        settings.agentSlope = 45;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.08f;
        settings.minRegionArea = 0.1f;
        var bounds = floor.GetComponent<MeshRenderer>().bounds;
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources,
            new Bounds(SmoothNavigationPath.ToNav(bounds.center), new Vector3(bounds.size.x + 2, 8, bounds.size.y + 2)),
            Vector3.zero, Quaternion.identity);
        foreach (var mesh in temporary) Object.DestroyImmediate(mesh);
        if (data == null) throw new Exception("NavMesh baking failed.");
        data.name = "ArenaNavigation";
        string path = folder + "ArenaNavigation.asset";
        var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (existing == null) AssetDatabase.CreateAsset(data, path);
        else
        {
            EditorUtility.CopySerialized(data, existing);
            Object.DestroyImmediate(data);
            data = existing;
            EditorUtility.SetDirty(data);
        }
        // Keep the navigation settings on a saved prefab in the arena SubScene.
        string prefabPath = folder + "ArenaNavigation.prefab";
        var root = new GameObject("ArenaNavigation", typeof(ArenaNavigationAuthoring));
        root.GetComponent<ArenaNavigationAuthoring>().Data = data;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        if (!scene.GetRootGameObjects().Any(item => item.name == "ArenaNavigation"))
            PrefabUtility.InstantiatePrefab(prefab, scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!loaded) EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.SaveAssets();
        var instance = NavMesh.AddNavMeshData(data);
        try
        {
            var triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices.Length == 0) throw new Exception("Saved NavMesh is empty.");
            return "Saved continuous XZ NavMesh for XY gameplay, radius 0.65, authored walls and stationary footprints. Vertices: " + triangulation.vertices.Length;
        }
        finally { instance.Remove(); }
    }

    private static void AddMesh(MeshFilter filter, float height, int area, List<NavMeshBuildSource> sources, List<Mesh> temporary)
    {
        var mesh = new Mesh { name = filter.name + "NavigationSource" };
        var points = filter.sharedMesh.vertices.Select(point =>
        {
            var world = filter.transform.TransformPoint(point);
            return new Vector3(world.x, height, world.y);
        }).ToArray();
        var triangles = filter.sharedMesh.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
            if (Vector3.Cross(points[triangles[i + 1]] - points[triangles[i]], points[triangles[i + 2]] - points[triangles[i]]).y < 0)
                (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
        mesh.vertices = points;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        temporary.Add(mesh);
        sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh, transform = Matrix4x4.identity, area = area });
    }
}
