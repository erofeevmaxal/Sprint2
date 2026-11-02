using System.Collections.Generic;
using Sprint2.Presentation.Arena;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sprint2.Editor
{
    internal static class CellMeshBuilder
    {
        internal static Mesh Build(Mesh floor, out CellVisual[] cells)
        {
            var source = floor.vertices;
            var triangles = floor.triangles;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var visuals = new List<CellVisual>();
            var bounds = floor.bounds;

            for (int y = Mathf.FloorToInt(bounds.min.y); y < Mathf.CeilToInt(bounds.max.y); y++)
            for (int x = Mathf.FloorToInt(bounds.min.x); x < Mathf.CeilToInt(bounds.max.x); x++)
            {
                int start = vertices.Count;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = source[triangles[i]], b = source[triangles[i + 1]], c = source[triangles[i + 2]];
                    if (Mathf.Max(a.x, Mathf.Max(b.x, c.x)) <= x || Mathf.Min(a.x, Mathf.Min(b.x, c.x)) >= x + 1
                        || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) <= y || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) >= y + 1) continue;

                    var polygon = new List<Vector2> { a, b, c };
                    polygon = Clip(polygon, 0, x, true);
                    polygon = Clip(polygon, 0, x + 1, false);
                    polygon = Clip(polygon, 1, y, true);
                    polygon = Clip(polygon, 1, y + 1, false);
                    for (int p = 1; p + 1 < polygon.Count; p++)
                    {
                        var first = polygon[p] - polygon[0];
                        var second = polygon[p + 1] - polygon[0];
                        if (Mathf.Abs(first.x * second.y - first.y * second.x) < 0.000001f) continue;
                        int vertex = vertices.Count;
                        vertices.Add(new Vector3(polygon[0].x, polygon[0].y, -0.004f));
                        vertices.Add(new Vector3(polygon[p].x, polygon[p].y, -0.004f));
                        vertices.Add(new Vector3(polygon[p + 1].x, polygon[p + 1].y, -0.004f));
                        indices.Add(vertex);
                        indices.Add(vertex + 1);
                        indices.Add(vertex + 2);
                    }
                }
                if (vertices.Count == start) continue;
                visuals.Add(new CellVisual { Coordinate = new Vector2Int(x, y), FirstVertex = start, VertexCount = vertices.Count - start });
            }

            var mesh = new Mesh { name = "TerritoryCells", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.colors32 = new Color32[vertices.Count];
            mesh.RecalculateBounds();
            cells = visuals.ToArray();
            return mesh;
        }

        private static List<Vector2> Clip(List<Vector2> input, int axis, float edge, bool minimum)
        {
            var output = new List<Vector2>();
            if (input.Count == 0) return output;
            var previous = input[input.Count - 1];
            bool wasInside = minimum ? previous[axis] >= edge : previous[axis] <= edge;
            foreach (var point in input)
            {
                bool inside = minimum ? point[axis] >= edge : point[axis] <= edge;
                if (inside != wasInside)
                    output.Add(Vector2.Lerp(previous, point, (edge - previous[axis]) / (point[axis] - previous[axis])));
                if (inside) output.Add(point);
                previous = point;
                wasInside = inside;
            }
            return output;
        }
    }
}
