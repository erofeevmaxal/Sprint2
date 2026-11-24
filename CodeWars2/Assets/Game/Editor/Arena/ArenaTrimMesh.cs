using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Editor
{
    internal static class ArenaTrimMesh
    {
        internal static Mesh Build(Mesh source, bool perimeter)
        {
            var positions = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            var edges = new Dictionary<(Vector2, Vector2), (Vector2 inward, int count)>();
            var vertices = source.vertices;
            var triangles = source.triangles;

            void Vertex(Vector2 p, float z, Color32 c)
            {
                indices.Add(positions.Count);
                positions.Add(new Vector3(p.x, p.y, z));
                colors.Add(c);
            }

            void Edge(Vector2 a, Vector2 b, Vector2 opposite)
            {
                a = (Vector2)Vector2Int.RoundToInt(a * 10000f) / 10000f;
                b = (Vector2)Vector2Int.RoundToInt(b * 10000f) / 10000f;
                var key = a.x < b.x || (a.x == b.x && a.y < b.y) ? (a, b) : (b, a);
                var normal = Vector2.Perpendicular(b - a).normalized;
                if (Vector2.Dot(normal, opposite - a) < 0) normal = -normal;
                edges.TryGetValue(key, out var existing);
                edges[key] = (normal, existing.count + 1);
            }

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector2 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                if (Mathf.Abs(Vector2.Dot(Vector2.Perpendicular(b - a), c - a)) < 0.000001f) continue;
                Edge(a, b, c);
                Edge(b, c, a);
                Edge(c, a, b);
                if (perimeter) continue;
                var offset = new Vector2(0.13f, -0.22f);
                var shadow = new Color32(8, 14, 36, 175);
                Vertex(a + offset, 0.025f, shadow);
                Vertex(b + offset, 0.025f, shadow);
                Vertex(c + offset, 0.025f, shadow);
            }

            foreach (var edge in edges)
            {
                if (edge.Value.count != 1) continue;
                var (a, b) = edge.Key;
                var inward = edge.Value.inward;
                Color32 Team(float x) => x < 0 ? new Color32(55, 175, 255, 255) : new Color32(255, 94, 120, 255);
                var light = Vector2.Dot(-inward, new Vector2(-0.5f, 0.85f));
                Color32 bevel = Color.Lerp(new Color32(32, 40, 65, 255), new Color32(217, 227, 255, 255), light * 0.5f + 0.5f);
                var ca = perimeter ? Team(a.x) : bevel;
                var cb = perimeter ? Team(b.x) : bevel;
                var inset = inward * (perimeter ? 0.11f : 0.085f);
                Vertex(a, -0.012f, ca); Vertex(b, -0.012f, cb); Vertex(b + inset, -0.012f, cb);
                Vertex(a, -0.012f, ca); Vertex(b + inset, -0.012f, cb); Vertex(a + inset, -0.012f, ca);
            }

            var mesh = new Mesh { name = source.name + "Trim" };
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
