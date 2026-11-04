using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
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

                // No mass or velocity: the instantiated object is a static obstacle.
                AddComponent(entity, new PhysicsCollider { Value = collider });
                AddSharedComponent(entity, new PhysicsWorldIndex());
            }
        }
    }
}
