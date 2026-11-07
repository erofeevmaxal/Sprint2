using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Editor
{
    public static class ArenaColliderGeometry
    {
        public static Mesh CreateMesh(Mesh source)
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
            foreach (var edge in edges)
            {
                if (edge.Value % 2 == 0) continue;
                var a = edge.Key.Item1;
                var b = edge.Key.Item2;
                int start = vertices.Count;
                // Extrude the flat XY wall so contacts have normals in the playing plane.
                vertices.Add(new Vector3(a.x, a.y, -2));
                vertices.Add(new Vector3(b.x, b.y, -2));
                vertices.Add(new Vector3(b.x, b.y, 2));
                vertices.Add(new Vector3(a.x, a.y, 2));
                indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = source.name + "Collider" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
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
