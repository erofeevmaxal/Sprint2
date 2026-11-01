using System.Collections.Generic;
using Sprint2.Arena;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sprint2.Editor
{
    internal static class ArenaCollisionAssets
    {
        internal static GameObject Create()
        {
            const string folder = "Assets/Game/Arena/Assets/Collision/";
            System.IO.Directory.CreateDirectory(folder);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Assets/Arena.prefab");
            var root = new GameObject("ArenaPhysics");
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name == "Floor" || filter.name == "Grid") continue;
                var mesh = Extrude(filter.sharedMesh);
                string path = folder + filter.name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null) AssetDatabase.CreateAsset(mesh, path);
                else
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    Object.DestroyImmediate(mesh);
                    mesh = existing;
                }

                var shape = new GameObject(filter.name, typeof(ArenaCollisionAuthoring));
                shape.transform.SetParent(root.transform, false);
                shape.GetComponent<ArenaCollisionAuthoring>().Mesh = mesh;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "ArenaPhysics.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // The artwork is flat XY geometry. Extrude its boundary edges so physics
        // contacts have normals in the playing plane, not along the camera axis.
        private static Mesh Extrude(Mesh source)
        {
            var points = source.vertices;
            var triangles = source.triangles;
            var edges = new Dictionary<(Vector2, Vector2), int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Edge(points[triangles[i]], points[triangles[i + 1]], edges);
                Edge(points[triangles[i + 1]], points[triangles[i + 2]], edges);
                Edge(points[triangles[i + 2]], points[triangles[i]], edges);
            }

            var vertices = new List<Vector3>();
            var indices = new List<int>();
            foreach (var pair in edges)
            {
                if (pair.Value % 2 == 0) continue;
                Vector2 a = pair.Key.Item1;
                Vector2 b = pair.Key.Item2;
                int start = vertices.Count;
                vertices.Add(new Vector3(a.x, a.y, -2));
                vertices.Add(new Vector3(b.x, b.y, -2));
                vertices.Add(new Vector3(b.x, b.y, 2));
                vertices.Add(new Vector3(a.x, a.y, 2));
                indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = source.name + "Collision", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Edge(Vector2 a, Vector2 b, Dictionary<(Vector2, Vector2), int> edges)
        {
            if (a.x > b.x || (a.x == b.x && a.y > b.y)) (a, b) = (b, a);
            var key = (a, b);
            edges.TryGetValue(key, out int count);
            edges[key] = count + 1;
        }
    }
}
