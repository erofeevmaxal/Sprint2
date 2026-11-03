using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.Arena
{
    public static class ArenaColliderGeometry
    {
        public static BlobAssetReference<Unity.Physics.Collider> Create(Mesh source, float4x4 bodyFromMesh)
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

            var vertices = new List<float3>();
            var indices = new List<int3>();
            foreach (var edge in edges)
            {
                if (edge.Value % 2 == 0) continue;
                var a = edge.Key.Item1;
                var b = edge.Key.Item2;
                int start = vertices.Count;
                // Extrude the flat XY wall so contacts have normals in the playing plane.
                vertices.Add(math.transform(bodyFromMesh, new float3(a.x, a.y, -2)));
                vertices.Add(math.transform(bodyFromMesh, new float3(b.x, b.y, -2)));
                vertices.Add(math.transform(bodyFromMesh, new float3(b.x, b.y, 2)));
                vertices.Add(math.transform(bodyFromMesh, new float3(a.x, a.y, 2)));
                indices.Add(new int3(start, start + 1, start + 2));
                indices.Add(new int3(start, start + 2, start + 3));
            }

            var material = Unity.Physics.Material.Default;
            material.Friction = 0;
            material.Restitution = 0;
            material.CollisionResponse = CollisionResponsePolicy.CollideRaiseCollisionEvents;
            using var vertexArray = new NativeArray<float3>(vertices.ToArray(), Allocator.Temp);
            using var triangleArray = new NativeArray<int3>(indices.ToArray(), Allocator.Temp);
            return Unity.Physics.MeshCollider.Create(vertexArray, triangleArray, CollisionFilter.Default, material);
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
