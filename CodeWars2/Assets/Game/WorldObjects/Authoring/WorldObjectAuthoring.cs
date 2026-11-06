using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Sprint2.WorldObjects.Selection;
using UnityEngine;
using UnityEngine.Serialization;

namespace Sprint2.WorldObjects
{
    public sealed class WorldObjectAuthoring : MonoBehaviour
    {
        public WorldObjectType Type = WorldObjectType.StationaryPoi;
        public bool HasDirection;
        [FormerlySerializedAs("Owner")] public AffiliationColor Color = AffiliationColor.Neutral;
        [Min(0.01f)] public float Radius = 0.7f;

        private sealed class WorldObjectBaker : Baker<WorldObjectAuthoring>
        {
            public override void Bake(WorldObjectAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new WorldObject { Type = authoring.Type, HasDirection = authoring.HasDirection });
                AddComponent(entity, new ColorAffiliation { Color = authoring.Color });
                AddComponent<ObjectReferenceId>(entity);

                if (authoring.Type == WorldObjectType.Module) return;

                var material = Unity.Physics.Material.Default;
                material.Friction = 0;
                material.Restitution = 0;
                material.CollisionResponse = CollisionResponsePolicy.CollideRaiseCollisionEvents;
                var collider = Unity.Physics.SphereCollider.Create(new SphereGeometry
                {
                    Center = float3.zero,
                    Radius = authoring.Radius
                }, CollisionFilter.Default, material);
                AddBlobAsset(ref collider, out _);

                AddComponent(entity, new PhysicsCollider { Value = collider });
                if (authoring.Type == WorldObjectType.MovablePoi)
                {
                    var mass = PhysicsMass.CreateDynamic(collider.Value.MassProperties, 1);
                    mass.InverseInertia = float3.zero;
                    AddComponent(entity, mass);
                    AddComponent<PhysicsVelocity>(entity);
                    AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
                }
                AddSharedComponent(entity, new PhysicsWorldIndex());
            }
        }
    }
}
