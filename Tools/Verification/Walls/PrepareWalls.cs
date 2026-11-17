using System;
using System.IO;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PrepareWalls
{
    private const string Folder = "Assets/Game/WorldObjects/Walls";
    private const string ArenaPath = "Assets/Game/Arena/Assets/Arena.prefab";
    private const string ScenePath = "Assets/Game/Scenes/WorldObjects.unity";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        Directory.CreateDirectory(Folder + "/Prefabs");
        Directory.CreateDirectory(Folder + "/Meshes");
        Directory.CreateDirectory(Folder + "/Materials");
        AssetDatabase.Refresh();
        string backup = Path.GetFullPath("../Tools/Verification/Walls/Artifacts/Before");
        Directory.CreateDirectory(backup);
        foreach (string path in new[] { ArenaPath, ScenePath })
            if (!File.Exists(Path.Combine(backup, Path.GetFileName(path))))
                File.Copy(path, Path.Combine(backup, Path.GetFileName(path)));

        var contents = PrefabUtility.LoadPrefabContents(ArenaPath);
        var materialPath = Folder + "/Materials/NeutralWall.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(contents.transform.Find("Perimeter").GetComponent<MeshRenderer>().sharedMaterial);
            material.name = "NeutralWall";
            material.color = new Color(0.55f, 0.55f, 0.55f, 1);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, materialPath);
        }

        int converted = 0;
        try
        {
            var originals = contents.GetComponentsInChildren<ArenaCollisionAuthoring>(true)
                .Where(wall => wall.name != "Perimeter").OrderBy(wall => wall.name).ToArray();
            foreach (var original in originals)
            {
                string name = original.name;
                var filter = original.GetComponent<MeshFilter>();
                var parent = original.transform.parent;
                var matrix = original.transform.localToWorldMatrix;
                var center = ArenaPlacement.Snap(original.GetComponent<MeshRenderer>().bounds.center, 1);
                center.z = 0.1f;
                var mesh = new Mesh { name = name + "Wall" };
                mesh.vertices = filter.sharedMesh.vertices.Select(vertex => matrix.MultiplyPoint3x4(vertex) - center).ToArray();
                mesh.triangles = filter.sharedMesh.triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh = SaveMesh(mesh, name);
                var root = new GameObject(name);
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                EditorUtility.CopySerialized(original.GetComponent<MeshRenderer>(), renderer);
                renderer.sharedMaterial = material;
                var wall = root.AddComponent<WallAuthoring>();
                wall.ObjectId = 20001 + converted;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/" + name + ".prefab");
                Object.DestroyImmediate(root);
                bool active = original.gameObject.activeSelf;
                int sibling = original.transform.GetSiblingIndex();
                Object.DestroyImmediate(original.gameObject);
                var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                replacement.transform.position = center;
                replacement.transform.SetSiblingIndex(sibling);
                replacement.SetActive(active);
                PrefabUtility.RecordPrefabInstancePropertyModifications(replacement.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(replacement);
                converted++;
            }
            PrefabUtility.SaveAsPrefabAsset(contents, ArenaPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }

        string[] shapes = { "Circle", "Square", "Triangle" };
        foreach (string shape in shapes)
        {
            var root = new GameObject(shape + "Wall");
            root.AddComponent<MeshFilter>().sharedMesh = SaveMesh(CreateShape(shape), shape);
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "Arena Objects";
            root.AddComponent<WallAuthoring>();
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/" + shape + "Wall.prefab");
            Object.DestroyImmediate(root);
        }

        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        int removed = 0;
        var locations = new[]
        {
            new Vector2(-15.5f, 0.5f), new Vector2(-2.5f, 6.5f), new Vector2(12.5f, -0.5f),
            new Vector2(-3.5f, -4.5f), new Vector2(3.5f, 4.5f), new Vector2(18.5f, -8.5f),
            new Vector2(-18.5f, 8.5f), new Vector2(-3.5f, 1.5f), new Vector2(3.5f, -1.5f)
        };
        for (int i = 0; i < locations.Length; i++)
        {
            string name = shapes[i / 3] + "Wall" + (i % 3 + 1);
            if (scene.GetRootGameObjects().Any(root => root.name == name)) continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/" + shapes[i / 3] + "Wall.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;
            instance.transform.position = new Vector3(locations[i].x, locations[i].y, 0.1f);
            var wall = instance.GetComponent<WallAuthoring>();
            wall.ObjectId = 20101 + i;
            wall.Color = AffiliationColor.Neutral;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(wall);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "Converted " + converted + " arena walls, removed " + removed + " painter spawn points, saved three shape prefabs and nine neutral instances. Perimeter remains static. No game was started.";
    }

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        string path = Folder + "/Meshes/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static Mesh CreateShape(string shape)
    {
        Vector3[] outline;
        if (shape == "Square") outline = new[] { new Vector3(-1.2f, -1.2f, 0), new Vector3(-1.2f, 1.2f, 0), new Vector3(1.2f, 1.2f, 0), new Vector3(1.2f, -1.2f, 0) };
        else if (shape == "Triangle") outline = new[] { new Vector3(-1.35f, -0.9f, 0), new Vector3(0, 1.4f, 0), new Vector3(1.35f, -0.9f, 0) };
        else outline = Enumerable.Range(0, 40).Select(i =>
        {
            float angle = -i * Mathf.PI * 2 / 40;
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 1.2f;
        }).ToArray();
        var vertices = new Vector3[outline.Length + 1];
        Array.Copy(outline, 0, vertices, 1, outline.Length);
        var indices = new int[outline.Length * 3];
        for (int i = 0; i < outline.Length; i++)
        {
            indices[i * 3] = 0;
            indices[i * 3 + 1] = i + 1;
            indices[i * 3 + 2] = (i + 1) % outline.Length + 1;
        }
        var mesh = new Mesh { name = shape + "Wall", vertices = vertices, triangles = indices };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

