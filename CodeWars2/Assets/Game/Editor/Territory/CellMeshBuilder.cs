using System.Collections.Generic;
using Sprint2.Presentation.Arena;
using UnityEngine;

namespace Sprint2.Editor
{
    internal static class CellMeshBuilder
    {
        internal static Mesh Build(Mesh floor, MeshFilter paintedCell, out CellVisual[] cells)
        {
            var source = floor.vertices;
            var triangles = floor.triangles;
            var paint = new PaintedCellMesh(paintedCell);
            var visuals = new List<CellVisual>();
            var floorPieces = new List<(List<Vector2> Polygon, float SignedArea)>();
            var bounds = floor.bounds;

            for (int y = Mathf.FloorToInt(bounds.min.y); y < Mathf.CeilToInt(bounds.max.y); y++)
            for (int x = Mathf.FloorToInt(bounds.min.x); x < Mathf.CeilToInt(bounds.max.x); x++)
            {
                int start = paint.VertexCount;
                var center = new Vector2(x + 0.5f, y + 0.5f);
                floorPieces.Clear();
                float floorArea = 0;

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
                    float signedArea = GetSignedArea(polygon);
                    if (signedArea == 0) continue;

                    floorPieces.Add((polygon, signedArea));
                    floorArea += Mathf.Abs(signedArea);
                }

                if (floorPieces.Count == 0) continue;

                if (paint.FitsCell && Mathf.Abs(1 - floorArea) < 0.000001f)
                    paint.AppendFullCell(center);
                else
                    foreach (var piece in floorPieces)
                        paint.AppendClipped(piece.Polygon, center, Mathf.Sign(piece.SignedArea));

                // A tiny piece of floor can sit entirely inside a rounded-off corner.
                if (paint.VertexCount == start)
                    foreach (var piece in floorPieces)
                        paint.AppendFloorPiece(piece.Polygon, center, Mathf.Sign(piece.SignedArea));

                visuals.Add(new CellVisual
                {
                    Coordinate = new Vector2Int(x, y),
                    FirstVertex = start,
                    VertexCount = paint.VertexCount - start
                });
            }

            cells = visuals.ToArray();
            return paint.CreateMesh();
        }

        private static float GetSignedArea(List<Vector2> polygon)
        {
            float twiceArea = 0;
            bool hasArea = false;
            for (int i = 1; i + 1 < polygon.Count; i++)
            {
                float cross = PaintedCellMesh.Cross(polygon[i] - polygon[0], polygon[i + 1] - polygon[0]);
                twiceArea += cross;
                hasArea |= Mathf.Abs(cross) >= 0.000001f;
            }

            return hasArea ? twiceArea * 0.5f : 0;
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
