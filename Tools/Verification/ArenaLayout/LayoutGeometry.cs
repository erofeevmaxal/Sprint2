using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class LayoutGeometry
{
    public static List<Vector2> Perimeter()
    {
        var quarter = new List<Vector2> { new Vector2(0, 14.65f), new Vector2(17.5f, 14.65f) };
        Curve(quarter, new Vector2(20.1f, 14.65f), new Vector2(22.2f, 12.55f), new Vector2(22.2f, 9.95f));
        quarter.Add(new Vector2(22.2f, 8.2f));
        Curve(quarter, new Vector2(22.2f, 6.7f), new Vector2(23.65f, 6.6f), new Vector2(23.65f, 4.1f));
        quarter.Add(new Vector2(23.65f, 0));
        var right = quarter.Concat(quarter.AsEnumerable().Reverse().Skip(1).Select(p => new Vector2(p.x, -p.y))).ToList();
        return right.Concat(right.AsEnumerable().Reverse().Skip(1).Take(right.Count - 2).Select(p => new Vector2(-p.x, p.y))).ToList();
    }

    private static void Curve(List<Vector2> path, Vector2 b, Vector2 c, Vector2 d)
    {
        var a = path[path.Count - 1];
        for (int i = 1; i <= 48; i++)
        {
            float t = i / 48f, s = 1 - t;
            path.Add(s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d);
        }
    }

    public static Mesh Ring(List<Vector2> path, float width, out List<Vector2> inner)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        inner = new List<Vector2>();
        for (int i = 0; i < path.Count; i++)
        {
            var tangent = (path[(i + 1) % path.Count] - path[(i + path.Count - 1) % path.Count]).normalized;
            var normal = new Vector2(-tangent.y, tangent.x) * width * 0.5f;
            vertices.Add(path[i] + normal);
            vertices.Add(path[i] - normal);
            inner.Add(path[i] - normal);
            int a = 2 * i, b = 2 * ((i + 1) % path.Count);
            indices.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
        }
        return Make(vertices, indices);
    }

    public static Mesh Polygon(IList<Vector2> points)
    {
        var vertices = points.Select(p => (Vector3)p).ToList();
        var center = points.Aggregate(Vector2.zero, (sum, p) => sum + p) / points.Count;
        vertices.Add(center);
        var indices = new List<int>();
        for (int i = 0; i < points.Count; i++) indices.AddRange(new[] { points.Count, i, (i + 1) % points.Count });
        return Make(vertices, indices);
    }

    public static Mesh Capsule(float length, float width)
    {
        float radius = width / 2, offset = (length - width) / 2;
        var points = new List<Vector2>();
        for (int side = 0; side < 2; side++)
            for (int i = 0; i <= 32; i++)
            {
                float angle = (-90 + side * 180 + i * 180f / 32) * Mathf.Deg2Rad;
                points.Add(new Vector2((side == 0 ? offset : -offset) + radius * Mathf.Cos(angle), radius * Mathf.Sin(angle)));
            }
        return Polygon(points);
    }

    public static Mesh Corner()
    {
        // Rounded L: horizontal arm, quarter-circle elbow, vertical arm.
        var path = new List<Vector2> { new Vector2(3.5f, 3), new Vector2(-3, 3) };
        for (int i = 1; i <= 32; i++)
        {
            float a = (90 + i * 90f / 32) * Mathf.Deg2Rad;
            path.Add(new Vector2(-3 + Mathf.Cos(a), 2 + Mathf.Sin(a)));
        }
        path.Add(new Vector2(-4, -2.5f));
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector2 tangent = i == 0 ? Vector2.left : i == path.Count - 1 ? Vector2.down :
                (path[i + 1] - path[i - 1]).normalized;
            var normal = new Vector2(-tangent.y, tangent.x) * 0.8f;
            vertices.Add(path[i] + normal);
            vertices.Add(path[i] - normal);
            if (i > 0) indices.AddRange(new[] { 2 * i - 2, 2 * i, 2 * i + 1, 2 * i - 2, 2 * i + 1, 2 * i - 1 });
        }
        foreach (var end in new[] { (path[0], -90f), (path[path.Count - 1], 180f) })
        {
            int start = vertices.Count;
            vertices.Add(end.Item1);
            for (int i = 0; i <= 32; i++)
            {
                float a = (end.Item2 + i * 180f / 32) * Mathf.Deg2Rad;
                vertices.Add(end.Item1 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.8f);
                if (i > 0) indices.AddRange(new[] { start, start + i, start + i + 1 });
            }
        }
        return Make(vertices, indices);
    }

    public static Mesh Grid(List<Vector2> outline)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int axis = 0; axis < 2; axis++)
            for (int line = -24; line <= 24; line++)
            {
                var hits = new List<float>();
                for (int i = 0; i < outline.Count; i++)
                {
                    var a = outline[i]; var b = outline[(i + 1) % outline.Count];
                    float av = axis == 0 ? a.x : a.y, bv = axis == 0 ? b.x : b.y;
                    if ((av <= line && bv > line) || (bv <= line && av > line))
                        hits.Add(Mathf.Lerp(axis == 0 ? a.y : a.x, axis == 0 ? b.y : b.x, (line - av) / (bv - av)));
                }
                hits.Sort();
                for (int i = 0; i + 1 < hits.Count; i += 2)
                {
                    int n = vertices.Count;
                    foreach (var p in new[] { new Vector2(line - 0.01f, hits[i]), new Vector2(line + 0.01f, hits[i]), new Vector2(line + 0.01f, hits[i + 1]), new Vector2(line - 0.01f, hits[i + 1]) })
                        vertices.Add(axis == 0 ? (Vector3)p : new Vector3(p.y, p.x));
                    indices.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
            }
        return Make(vertices, indices);
    }

    public static Mesh Make(List<Vector3> vertices, List<int> indices)
    {
        // All faces point toward the arena camera at negative Z.
        for (int i = 0; i < indices.Count; i += 3)
            if (Vector3.Cross(vertices[indices[i + 1]] - vertices[indices[i]], vertices[indices[i + 2]] - vertices[indices[i]]).z > 0)
                (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
