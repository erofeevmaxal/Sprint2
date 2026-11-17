using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Presentation.Affiliation;
using Sprint2.Presentation.Arena;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.WorldObjects.Walls
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(ColorMaterialAuthoring))]
    public sealed class WallAuthoring : MonoBehaviour
    {
        [Min(1)] public float Mass = 50;
        [Min(1)] public int PaintCapacity = 10;
        [Min(1)] public int ObjectId = 20000;
        public AffiliationColor Color = AffiliationColor.Neutral;

        private void Update() => ArenaPlacement.SnapInScene(transform, 1, ArenaRenderOrder.WallDepth);

        private sealed class WallBaker : Baker<WallAuthoring>
        {
            public override void Bake(WallAuthoring authoring)
            {
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                DependsOn(mesh);
                var entity = GetEntity(TransformUsageFlags.Dynamic | TransformUsageFlags.WorldSpace);
                AddComponent<Wall>(entity);
                int capacity = math.max(1, authoring.PaintCapacity);
                AddComponent(entity, new WallPaint
                {
                    Capacity = capacity,
                    Blue = authoring.Color == AffiliationColor.Blue ? capacity : 0,
                    Red = authoring.Color == AffiliationColor.Red ? capacity : 0
                });
                AddComponent(entity, new WorldObject { Type = WorldObjectType.Wall });
                AddComponent(entity, new ColorAffiliation { Color = authoring.Color });
                AddComponent(entity, new ObjectReferenceId { Value = authoring.ObjectId });
                var shape = AddBuffer<WallShapeTriangle>(entity);
                var footprint = AddBuffer<ArenaWallTriangle>(entity);
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                using var children = new NativeList<CompoundCollider.ColliderBlobInstance>(Allocator.Temp);
                var material = Unity.Physics.Material.Default;
                material.Friction = 0.5f;
                material.Restitution = 0;
                var parameters = ConvexHullGenerationParameters.Default;
                parameters.BevelRadius = 0;

                for (int i = 0; i < indices.Length; i += 3)
                {
                    float2 a = ((float3)vertices[indices[i]]).xy;
                    float2 b = ((float3)vertices[indices[i + 1]]).xy;
                    float2 c = ((float3)vertices[indices[i + 2]]).xy;
                    if (math.abs(math.determinant(new float2x2(b - a, c - a))) <= 1e-6f) continue;
                    shape.Add(new WallShapeTriangle { A = a, B = b, C = c });
                    footprint.Add(new ArenaWallTriangle
                    {
                        A = ((float3)authoring.transform.TransformPoint(new Vector3(a.x, a.y, 0))).xy,
                        B = ((float3)authoring.transform.TransformPoint(new Vector3(b.x, b.y, 0))).xy,
                        C = ((float3)authoring.transform.TransformPoint(new Vector3(c.x, c.y, 0))).xy
                    });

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

                var collider = CompoundCollider.Create(children.AsArray());
                foreach (var child in children) child.Collider.Dispose();
                AddBlobAsset(ref collider, out _);
                AddComponent(entity, new PhysicsCollider { Value = collider });
                var mass = PhysicsMass.CreateDynamic(collider.Value.MassProperties, authoring.Mass);
                mass.InverseInertia.x = 0;
                mass.InverseInertia.y = 0;
                AddComponent(entity, mass);
                AddComponent<PhysicsVelocity>(entity);
                AddSharedComponent(entity, new PhysicsWorldIndex());
                AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
                AddComponent(entity, new PhysicsDamping { Linear = 1, Angular = 1 });
            }
        }
    }
}
