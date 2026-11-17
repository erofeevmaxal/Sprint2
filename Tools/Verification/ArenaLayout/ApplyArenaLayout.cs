using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Editor;
using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ApplyArenaLayout
{
    private const string Arena = "Assets/Game/Arena/Assets/";
    private const string Walls = "Assets/Game/WorldObjects/Walls/";
    private const string Layout = Walls + "ReferenceLayout/";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        if (scene.isDirty) EditorSceneManager.SaveScene(scene);
        Backup();
        Directory.CreateDirectory(Layout + "Meshes");
        Directory.CreateDirectory(Layout + "Prefabs");
        AssetDatabase.Refresh();

        var root = PrefabUtility.LoadPrefabContents(Arena + "Arena.prefab");
        try
        {
            var ring = LayoutGeometry.Ring(LayoutGeometry.Perimeter(), 0.7f, out var inner);
            var perimeter = root.transform.Find("Perimeter");
            var visual = SaveMesh(ring, Arena + "Meshes/Perimeter.asset", "Perimeter Uniform");
            perimeter.GetComponent<MeshFilter>().sharedMesh = visual;
            perimeter.GetComponent<MeshCollider>().sharedMesh = SaveMesh(ArenaColliderGeometry.CreateMesh(visual), Arena + "Colliders/Perimeter.asset", "Perimeter Collider");
            var floor = root.transform.Find("Floor").GetComponent<MeshFilter>();
            SaveMesh(LayoutGeometry.Polygon(inner), AssetDatabase.GetAssetPath(floor.sharedMesh), "Floor");
            var grid = root.transform.Find("Grid").GetComponent<MeshFilter>();
            SaveMesh(LayoutGeometry.Grid(inner), AssetDatabase.GetAssetPath(grid.sharedMesh), "Grid");

            foreach (var wall in root.GetComponentsInChildren<WallAuthoring>(true)) Object.DestroyImmediate(wall.gameObject);
            int id = 20001;
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                {
                    var mesh = LayoutGeometry.Corner();
                    TransformMesh(mesh, p => new Vector3(-x * p.x, y * p.y, 0));
                    AddWall(root, (y > 0 ? "North" : "South") + (x < 0 ? "West" : "East"), mesh, new Vector2(x * 11.5f, y * 8), id++);
                }
            AddWall(root, "NorthCenter", LayoutGeometry.Capsule(6, 1.5f), new Vector2(0, 6.5f), id++);
            AddWall(root, "SouthCenter", LayoutGeometry.Capsule(6, 1.5f), new Vector2(0, -6.5f), id++);
            AddWall(root, "WestCenter", LayoutGeometry.Capsule(4.2f, 1.5f), new Vector2(-8, 0), id++);
            AddWall(root, "EastCenter", LayoutGeometry.Capsule(4.2f, 1.5f), new Vector2(8, 0), id++);
            AddWall(root, "WestBaseCover", LayoutGeometry.Capsule(2.7f, 1.1f), new Vector2(-18, 0), id++);
            AddWall(root, "EastBaseCover", LayoutGeometry.Capsule(2.7f, 1.1f), new Vector2(18, 0), id++);
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                {
                    var mesh = LayoutGeometry.Polygon(new[] { new Vector2(-0.95f, -0.9f), new Vector2(-0.95f, 0), new Vector2(0.2f, 1.2f), new Vector2(1.05f, 1.2f), new Vector2(1, 0.4f), new Vector2(-0.2f, -0.85f) });
                    TransformMesh(mesh, p => new Vector3(-x * p.x, y * p.y, 0));
                    AddWall(root, "CenterDiagonal" + (x < 0 ? "West" : "East") + (y > 0 ? "North" : "South"), mesh, new Vector2(x * 3.7f, y * 2.8f), id++);
                }
            PrefabUtility.SaveAsPrefabAsset(root, Arena + "Arena.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // Remove previous scene overrides, so all fourteen saved prefab walls use the reference arrangement.
        var arenaInstance = scene.GetRootGameObjects().Single(o => o.name == "Arena");
        PrefabUtility.RevertPrefabInstance(arenaInstance, InteractionMode.AutomatedAction);
        foreach (var wall in scene.GetRootGameObjects().Where(o => o.GetComponent<WallAuthoring>() != null)) Object.DestroyImmediate(wall);

        var modules = scene.GetRootGameObjects().Where(o => o.name.StartsWith("ModuleSpawn")).OrderBy(o => o.name).ToArray();
        var locations = new[] { new Vector2(-13.5f, 0.5f), new Vector2(13.5f, 0.5f), new Vector2(0.5f, 11.5f), new Vector2(0.5f, -11.5f) };
        for (int i = 0; i < modules.Length; i++)
        {
            if (i >= locations.Length) { Object.DestroyImmediate(modules[i]); continue; }
            modules[i].transform.position = locations[i];
            PrefabUtility.RecordPrefabInstancePropertyModifications(modules[i].transform);
        }
        foreach (var poi in scene.GetRootGameObjects().Where(o => o.name.EndsWith("Poi") && o.name != "CenterPoi"))
        {
            poi.transform.position = new Vector3(Mathf.Sign(poi.transform.position.x) * 12, Mathf.Sign(poi.transform.position.y) * 8, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(poi.transform);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        TerritoryViewAssets.RebuildPaintedCells();
        ArenaNavigationAssets.Rebuild();
        AssetDatabase.SaveAssets();
        return "Saved reference layout: 14 prefab walls, 4 module points, 5 POI; uniform perimeter width 0.7; rebuilt collider, cells and navigation. No Play Mode.";
    }

    private static void Backup()
    {
        string backup = Path.GetFullPath("../Tools/Verification/ArenaLayout/Artifacts/Before-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        var paths = new[] { Arena, "Assets/Game/Arena/Cells/Assets/", Walls,
            "Assets/Game/Robots/Navigation/Assets/", "Assets/Art/Meshes/Arena/",
            "Assets/Game/Scenes/WorldObjects.unity" };
        foreach (string path in paths)
            foreach (string file in Directory.Exists(path) ? Directory.GetFiles(path, "*", SearchOption.AllDirectories) : new[] { path })
            {
                string destination = Path.Combine(backup, file);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination);
            }
        File.WriteAllLines(Path.Combine(backup, "restore-manifest.txt"), paths);
    }

    private static void AddWall(GameObject arena, string name, Mesh mesh, Vector2 center, int id)
    {
        var position = ArenaPlacement.Snap(new Vector3(center.x, center.y, 0.1f), 1);
        TransformMesh(mesh, p => p + new Vector3(center.x - position.x, center.y - position.y, 0));
        var saved = SaveMesh(mesh, Layout + "Meshes/" + name + ".asset", name);
        string path = Layout + "Prefabs/" + name + ".prefab";
        var template = PrefabUtility.LoadPrefabContents(Walls + "Prefabs/NorthEast.prefab");
        try
        {
            template.name = name;
            template.transform.position = Vector3.zero;
            template.GetComponent<MeshFilter>().sharedMesh = saved;
            template.GetComponent<WallAuthoring>().ObjectId = id;
            PrefabUtility.SaveAsPrefabAsset(template, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(template); }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), arena.transform);
        instance.transform.localPosition = position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
    }

    private static void TransformMesh(Mesh mesh, Func<Vector3, Vector3> map)
    {
        var vertices = mesh.vertices.Select(map).ToList();
        var corrected = LayoutGeometry.Make(vertices, mesh.triangles.ToList());
        EditorUtility.CopySerialized(corrected, mesh);
        Object.DestroyImmediate(corrected);
    }

    private static Mesh SaveMesh(Mesh mesh, string path, string name)
    {
        mesh.name = name;
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        existing.Clear();
        existing.vertices = mesh.vertices;
        existing.triangles = mesh.triangles;
        existing.RecalculateNormals();
        existing.RecalculateBounds();
        existing.UploadMeshData(false);
        existing.name = name;
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }
}
