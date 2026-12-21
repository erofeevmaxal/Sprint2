using Sprint2.Arena;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;
using Collider = Unity.Physics.Collider;

namespace Sprint2.WorldObjects.Walls
{
    internal static class WallShapeBaking
    {
        internal static BlobAssetReference<Collider> Bake(Mesh mesh, Transform transform, bool convex,
            DynamicBuffer<WallShapeTriangle> shape, DynamicBuffer<ArenaWallTriangle> footprint,
            float friction = 0.5f, float restitution = 0f)
        {
            var vertices = mesh.vertices;
            // NonUniformScale stores scale in the render matrix, outside the physics pose.
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = Vector3.Scale(vertices[i], transform.lossyScale);

            var pose = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            var indices = mesh.triangles;
            var material = Unity.Physics.Material.Default;
            material.Friction = friction;
            material.Restitution = restitution;
            var parameters = ConvexHullGenerationParameters.Default;
            parameters.BevelRadius = 0;
            using var children = new NativeList<CompoundCollider.ColliderBlobInstance>(Allocator.Temp);

            for (int i = 0; i < indices.Length; i += 3)
            {
                float2 a = ((float3)vertices[indices[i]]).xy;
                float2 b = ((float3)vertices[indices[i + 1]]).xy;
                float2 c = ((float3)vertices[indices[i + 2]]).xy;
                if (math.abs(math.determinant(new float2x2(b - a, c - a))) <= 1e-6f) continue;
                shape.Add(new WallShapeTriangle { A = a, B = b, C = c });
                footprint.Add(new ArenaWallTriangle
                {
                    A = ((float3)pose.MultiplyPoint3x4(new Vector3(a.x, a.y, 0))).xy,
                    B = ((float3)pose.MultiplyPoint3x4(new Vector3(b.x, b.y, 0))).xy,
                    C = ((float3)pose.MultiplyPoint3x4(new Vector3(c.x, c.y, 0))).xy
                });

                if (convex) continue;
                using var prism = new NativeArray<float3>(new[]
                {
                    new float3(a, -0.5f), new float3(b, -0.5f), new float3(c, -0.5f),
                    new float3(a, 0.5f), new float3(b, 0.5f), new float3(c, 0.5f)
                }, Allocator.Temp);
                children.Add(new CompoundCollider.ColliderBlobInstance
                {
                    Collider = ConvexCollider.Create(prism, parameters, CollisionFilter.Default, material),
                    CompoundFromChild = RigidTransform.identity
                });
            }

            // One smooth perimeter avoids internal seams when sliding a convex block along a gate.
            if (convex)
            {
                using var points = new NativeList<float3>(vertices.Length * 2, Allocator.Temp);
                foreach (var vertex in vertices)
                {
                    float2 xy = ((float3)vertex).xy;
                    points.Add(new float3(xy, -0.5f));
                    points.Add(new float3(xy, 0.5f));
                }
                return ConvexCollider.Create(points.AsArray(), parameters, CollisionFilter.Default, material);
            }

            var collider = CompoundCollider.Create(children.AsArray());
            foreach (var child in children) child.Collider.Dispose();
            return collider;
        }
    }
}
