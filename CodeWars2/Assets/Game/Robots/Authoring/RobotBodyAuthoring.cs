using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.Robots
{
    public sealed class RobotBodyAuthoring : MonoBehaviour
    {
        [Range(0, 1)] public int Player;
        [Min(0)] public int Slot;
        public AffiliationColor Color = AffiliationColor.Blue;
        [Min(0.01f)] public float Radius = 0.55f;
        [Min(0.01f)] public float Speed = 4;
        [Min(0.01f)] public float AccelerationTime = 0.2f;
        [Min(0.01f)] public float BrakingTime = 0.2f;
        [Min(1)] public float TurnSpeed = 180;
        [Min(1)] public float PaintCapacity = 20;

        private sealed class RobotBaker : Baker<RobotBodyAuthoring>
        {
            public override void Bake(RobotBodyAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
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

                var mass = PhysicsMass.CreateDynamic(collider.Value.MassProperties, 1);
                mass.InverseInertia = float3.zero;

                AddComponent(entity, new RobotIdentity { Player = authoring.Player, Slot = authoring.Slot });
                AddComponent(entity, new ObjectReferenceId { Value = 10000 + authoring.Player * 100 + authoring.Slot });
                AddComponent(entity, new ColorAffiliation { Color = authoring.Color });
                AddComponent(entity, new RobotPaint { Capacity = authoring.PaintCapacity });
                AddComponent<RobotEquipment>(entity);
                AddComponent(entity, new RobotMotion
                {
                    Speed = authoring.Speed,
                    AccelerationTime = authoring.AccelerationTime,
                    BrakingTime = authoring.BrakingTime,
                    TurnSpeed = math.radians(authoring.TurnSpeed)
                });
                AddComponent(entity, new PhysicsCollider { Value = collider });
                AddComponent(entity, mass);
                AddComponent<PhysicsVelocity>(entity);
                AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
                AddSharedComponent(entity, new PhysicsWorldIndex());
            }
        }
    }
}
