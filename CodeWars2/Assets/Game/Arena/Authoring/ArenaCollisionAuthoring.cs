using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.Arena
{
    public sealed class ArenaCollisionAuthoring : MonoBehaviour
    {
        public Mesh Mesh;

        private sealed class CollisionBaker : Baker<ArenaCollisionAuthoring>
        {
            public override void Bake(ArenaCollisionAuthoring authoring)
            {
                DependsOn(authoring.Mesh);
                var source = authoring.Mesh.vertices;
                var indices = authoring.Mesh.triangles;
                var vertices = new NativeArray<float3>(source.Length, Allocator.Temp);
                var triangles = new NativeArray<int3>(indices.Length / 3, Allocator.Temp);
                for (int i = 0; i < source.Length; i++) vertices[i] = source[i];
                for (int i = 0; i < triangles.Length; i++)
                    triangles[i] = new int3(indices[i * 3], indices[i * 3 + 1], indices[i * 3 + 2]);

                var material = Unity.Physics.Material.Default;
                material.Friction = 0;
                material.Restitution = 0;
                material.CollisionResponse = CollisionResponsePolicy.CollideRaiseCollisionEvents;
                var collider = Unity.Physics.MeshCollider.Create(vertices, triangles,
                    CollisionFilter.Default, material);
                vertices.Dispose();
                triangles.Dispose();
                AddBlobAsset(ref collider, out _);

                var entity = GetEntity(TransformUsageFlags.Renderable);
                AddComponent(entity, new PhysicsCollider { Value = collider });
                AddSharedComponent(entity, new PhysicsWorldIndex());
            }
        }
    }
}
