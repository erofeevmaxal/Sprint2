using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sprint2.Editor
{
    internal sealed class PaintedCellMesh
    {
        private readonly PaintVertex[] template;
        private readonly int[] triangles;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> indices = new List<int>();
        private List<PaintVertex> input = new List<PaintVertex>(8);
        private List<PaintVertex> output = new List<PaintVertex>(8);

        internal int VertexCount => vertices.Count;
        internal bool FitsCell { get; }

        internal PaintedCellMesh(MeshFilter filter)
        {
            var source = filter.sharedMesh;
            var positions = source.vertices;
            var sourceUv = source.uv;
            triangles = source.triangles;
            template = new PaintVertex[positions.Length];
            var transform = filter.transform;
            var matrix = Matrix4x4.TRS(transform.localPosition, transform.localRotation, transform.localScale);
            FitsCell = true;

            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 position = matrix.MultiplyPoint3x4(positions[i]);
                Vector2 textureCoordinate = sourceUv.Length == 0 ? (Vector2)positions[i] + Vector2.one * 0.5f : sourceUv[i];
                template[i] = new PaintVertex(position, textureCoordinate);
                FitsCell &= Mathf.Abs(position.x) <= 0.5f && Mathf.Abs(position.y) <= 0.5f;
            }
        }

        internal void AppendFullCell(Vector2 center)
        {
            int start = vertices.Count;
            foreach (var vertex in template)
                AddVertex(vertex, center);
            foreach (int index in triangles)
                indices.Add(start + index);
        }

        internal void AppendClipped(List<Vector2> floor, Vector2 center, float winding)
        {
            for (int i = 0; i < triangles.Length; i += 3)
            {
                input.Clear();
                input.Add(template[triangles[i]]);
                input.Add(template[triangles[i + 1]]);
                input.Add(template[triangles[i + 2]]);

                for (int edge = 0; edge < floor.Count && input.Count >= 3; edge++)
                {
                    Vector2 start = floor[edge] - center;
                    Vector2 direction = floor[(edge + 1) % floor.Count] - floor[edge];
                    Clip(start, direction, winding);
                }

                AppendPolygon(center);
            }
        }

        internal void AppendFloorPiece(List<Vector2> floor, Vector2 center, float winding)
        {
            input.Clear();
            foreach (var point in floor)
            {
                Vector2 position = point - center;
                input.Add(new PaintVertex(position, position + Vector2.one * 0.5f));
            }

            if (winding > 0) input.Reverse();
            AppendPolygon(center);
        }

        internal Mesh CreateMesh()
        {
            var mesh = new Mesh { name = "TerritoryCells", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.colors32 = new Color32[vertices.Count];
            return mesh;
        }

        private void Clip(Vector2 start, Vector2 direction, float winding)
        {
            output.Clear();
            PaintVertex previous = input[input.Count - 1];
            float previousDistance = winding * Cross(direction, previous.Position - start);

            foreach (var point in input)
            {
                float distance = winding * Cross(direction, point.Position - start);
                bool inside = distance >= 0;

                if (inside != (previousDistance >= 0))
                {
                    float fraction = previousDistance / (previousDistance - distance);
                    output.Add(new PaintVertex(
                        Vector2.Lerp(previous.Position, point.Position, fraction),
                        Vector2.Lerp(previous.Uv, point.Uv, fraction)));
                }

                if (inside) output.Add(point);
                previous = point;
                previousDistance = distance;
            }

            (input, output) = (output, input);
        }

        private void AddVertex(PaintVertex vertex, Vector2 center)
        {
            Vector2 position = vertex.Position + center;
            vertices.Add(new Vector3(position.x, position.y, -0.004f));
            uv.Add(vertex.Uv);
        }

        private void AppendPolygon(Vector2 center)
        {
            int start = vertices.Count;
            for (int i = 1; i + 1 < input.Count; i++)
            {
                Vector2 a = input[i].Position - input[0].Position;
                Vector2 b = input[i + 1].Position - input[0].Position;
                if (Mathf.Abs(Cross(a, b)) < 0.00000001f) continue;

                indices.Add(start);
                indices.Add(start + i);
                indices.Add(start + i + 1);
            }

            if (indices.Count == 0 || indices[indices.Count - 1] < start) return;
            foreach (var vertex in input)
                AddVertex(vertex, center);
        }

        internal static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private readonly struct PaintVertex
        {
            internal readonly Vector2 Position;
            internal readonly Vector2 Uv;

            internal PaintVertex(Vector2 position, Vector2 uv)
            {
                Position = position;
                Uv = uv;
            }
        }
    }
}
