using System;
using Sprint2.Arena;
using Sprint2.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AlignWallMeshes
{
    private const string Art = "Assets/Art/Meshes/Arena/Assets/Meshes/";
    private const string Arena = "Assets/Game/Arena/Assets/";

    private static readonly (float Source, float Target)[] CornerX =
    {
        (5.394737f, 5), (6.815789f, 6.5f), (13.131579f, 13), (14.552632f, 14.5f), (15.973684f, 16)
    };

    private static readonly (float Source, float Target)[] CornerY =
    {
        (2.157895f, 2), (3.578947f, 3.5f), (5, 5), (6.315789f, 6.5f), (7.736842f, 8)
    };

    private static readonly (float Source, float Target)[] PerimeterX =
    {
        (0, 0), (21.18421f, 21), (21.710526f, 22), (23.289474f, 23), (23.81579f, 24)
    };

    private static readonly (float Source, float Target)[] PerimeterY =
    {
        (-14.421053f, -15), (-13.894737f, -14), (13.842105f, 14), (14.368421f, 15)
    };

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        var root = PrefabUtility.LoadPrefabContents(Arena + "Arena.prefab");
        try
        {
            AlignCorner(root, "SouthEast", 1, 1);
            AlignCorner(root, "SouthWest", -1, 1);
            AlignCorner(root, "NorthEast", 1, -1);
            AlignCorner(root, "NorthWest", -1, -1);

            Align(root, "Perimeter", "Perimeter", vertex =>
            {
                vertex.x = Mathf.Sign(vertex.x) * Map(Mathf.Abs(vertex.x), PerimeterX);
                vertex.y = Map(vertex.y, PerimeterY);
                return vertex;
            });
            AlignPair(root, "NorthGate", "SouthGate", 11, 13.842105f, 11, 14);
            AlignPair(root, "NorthCenter", "SouthCenter", 3.736842f, 8.105263f, 4, 8);
            PrefabUtility.SaveAsPrefabAsset(root, Arena + "Arena.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        TerritoryViewAssets.RebuildPaintedCells();
        ArenaNavigationAssets.Rebuild();
        AssetDatabase.SaveAssets();
        return "Aligned all wall meshes and their colliders, rebuilt the cell masks and navigation.";
    }

    private static void AlignCorner(GameObject root, string name, int xSign, int ySign)
    {
        // The four corner instances in WorldObjects sit at Y = +9 or -9.
        Align(root, name, "SouthEast", vertex =>
        {
            vertex.x = xSign * Map(vertex.x, CornerX);
            vertex.y = ySign * (Map(vertex.y + 9, CornerY) - 9);
            return vertex;
        }, xSign != ySign);
    }

    private static void AlignPair(GameObject root, string north, string south,
        float oldBottom, float oldTop, float bottom, float top)
    {
        Vector3 Remap(Vector3 vertex)
        {
            vertex.x = vertex.x / 1.2105263f;
            vertex.y = Mathf.Lerp(bottom, top, Mathf.InverseLerp(oldBottom, oldTop, vertex.y));
            return vertex;
        }

        Align(root, north, north, Remap);
        Align(root, south, north, vertex =>
        {
            var mapped = Remap(vertex);
            mapped.y = -mapped.y;
            return mapped;
        }, true);
    }

    private static float Map(float value, (float Source, float Target)[] anchors)
    {
        for (int i = 0; i < anchors.Length; i++)
        {
            var current = anchors[i];
            if (Mathf.Abs(value - current.Source) < 0.0001f) return current.Target;
            if (value >= current.Source || i == 0) continue;
            var previous = anchors[i - 1];
            return Mathf.Lerp(previous.Target, current.Target, Mathf.InverseLerp(previous.Source, current.Source, value));
        }
        var last = anchors[anchors.Length - 1];
        return value + last.Target - last.Source;
    }

    private static void Align(GameObject root, string name, string source, Func<Vector3, Vector3> map, bool mirror = false)
    {
        var wall = root.transform.Find(name);
        var mesh = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Mesh>(Art + source + ".asset"));
        mesh.name = name + " Grid";
        var vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = map(vertices[i]);
        mesh.vertices = vertices;
        if (mirror)
        {
            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
                (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            mesh.triangles = triangles;
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var visual = SaveMesh(mesh, Arena + "Meshes/" + name + ".asset");
        wall.GetComponent<MeshFilter>().sharedMesh = visual;
        var collision = ArenaColliderGeometry.CreateMesh(visual);
        wall.GetComponent<MeshCollider>().sharedMesh = SaveMesh(collision, Arena + "Colliders/" + name + ".asset");
    }

    private static Mesh SaveMesh(Mesh mesh, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }
}
