using Sprint2.Balance;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Presentation.Affiliation;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.WorldObjects.Walls
{
    [RequireComponent(typeof(MeshFilter), typeof(ColorMaterialAuthoring))]
    public sealed class WallAuthoring : MonoBehaviour
    {
        public TextAsset Config;
        public bool Convex;
        [Min(1)] public int ObjectId = 20000;
        public AffiliationColor Color = AffiliationColor.Neutral;

        private sealed class WallBaker : Baker<WallAuthoring>
        {
            public override void Bake(WallAuthoring authoring)
            {
                var balance = BalanceConfig.Read<WallBalance>(this, authoring.Config);
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                DependsOn(mesh);
                var entity = GetEntity(TransformUsageFlags.Dynamic | TransformUsageFlags.WorldSpace |
                    TransformUsageFlags.NonUniformScale);
                AddComponent<Wall>(entity);
                int capacity = math.max(1, balance.PaintCapacity);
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
                var physics = balance.Physics;
                var collider = WallShapeBaking.Bake(mesh, authoring.transform, authoring.Convex, shape, footprint,
                    math.max(0, physics.Friction), math.saturate(physics.Restitution));
                AddBlobAsset(ref collider, out _);
                AddComponent(entity, new PhysicsCollider { Value = collider });

                var mass = PhysicsMass.CreateDynamic(collider.Value.MassProperties, math.max(0.001f, physics.Mass));
                mass.InverseInertia.x = 0;
                mass.InverseInertia.y = 0;
                AddComponent(entity, mass);
                AddComponent<PhysicsVelocity>(entity);
                AddSharedComponent(entity, new PhysicsWorldIndex());
                AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
                AddComponent(entity, new PhysicsDamping
                {
                    Linear = math.max(0, physics.LinearDamping),
                    Angular = math.max(0, physics.AngularDamping)
                });
            }
        }
    }
}
