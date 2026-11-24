using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Equipment;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.Robots
{
    [ExecuteAlways]
    [RequireComponent(typeof(UnityEngine.SphereCollider))]
    public sealed class RobotBodyAuthoring : MonoBehaviour
    {
        [Range(0, 1)] public int Player;
        [Min(0)] public int Slot;
        public AffiliationColor Color = AffiliationColor.Blue;
        [Min(0.01f)] public float Speed = 4;
        [Min(0.01f)] public float AccelerationTime = 0.2f;
        [Min(0.01f)] public float BrakingTime = 0.2f;
        [Min(1)] public float TurnSpeed = 180;
        [Min(1)] public float PaintCapacity = 20;
        [Min(0)] public float PaintRefillPerSecond = 5;
        public RobotShootingConfig ShootingConfig;
        [Min(1)] public float Health = 100;
        [Min(0)] public float EnemyTerritoryDamagePerSecond = 5;
        public RobotKind Kind;
        [Min(0.1f)] public float Mass = 1;
        [Min(0)] public float AttackRecharge = 20;
        [Range(0, 100)] public float AttackCost = 4;
        [Min(0)] public float AttackCooldown = 0.5f;
        [Min(1)] public float AttackDamage = 10;
        [Header("Толчок")]
        [Min(0.1f)] public float PushDistance = 2;
        [Min(0.1f)] public float PushSpeed = 12;
        [Min(0)] public float PushRecoil = 0.35f;

        private void Update() => ArenaPlacement.SnapInScene(transform, 1);

        private sealed class RobotBaker : Baker<RobotBodyAuthoring>
        {
            public override void Bake(RobotBodyAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                var mass = PhysicsMass.CreateDynamic(MassProperties.UnitSphere, authoring.Mass);
                mass.InverseInertia = float3.zero;

                AddComponent(entity, new RobotIdentity { Player = authoring.Player, Slot = authoring.Slot });
                AddComponent(entity, new RobotHome
                {
                    Pose = Unity.Transforms.LocalTransform.FromPositionRotation(
                        authoring.transform.position, authoring.transform.rotation)
                });
                AddComponent(entity, new WorldObject { Type = WorldObjectType.Robot });
                AddComponent(entity, CombatHealth.Full(authoring.Health, authoring.EnemyTerritoryDamagePerSecond));
                AddComponent(entity, new RobotAttack
                {
                    Kind = authoring.Kind,
                    Stamina = 100,
                    Recharge = authoring.AttackRecharge,
                    Cost = authoring.AttackCost,
                    Cooldown = authoring.AttackCooldown,
                    Damage = authoring.AttackDamage,
                    BlockedAt = double.NegativeInfinity
                });
                AddComponent(entity, new ObjectReferenceId { Value = 10000 + authoring.Player * 100 + authoring.Slot });
                AddComponent(entity, new ColorAffiliation { Color = authoring.Color });
                AddComponent(entity, new RobotPaint
                {
                    Amount = authoring.PaintCapacity,
                    Capacity = authoring.PaintCapacity,
                    BaseCapacity = authoring.PaintCapacity,
                    RefillPerSecond = authoring.PaintRefillPerSecond
                });
                AddComponent<RobotEquipment>(entity);
                AddBuffer<CollectedUpgrade>(entity);
                if (authoring.ShootingConfig != null)
                {
                    var config = authoring.ShootingConfig;
                    DependsOn(config);
                    AddComponent(entity, new RobotWeapon
                    {
                        BulletPrefab = GetEntity(config.BulletPrefab, TransformUsageFlags.Dynamic),
                        Cooldown = config.Cooldown,
                        BulletSpeed = config.BulletSpeed
                    });
                }
                AddComponent(entity, new RobotMotion
                {
                    Speed = authoring.Speed,
                    AccelerationTime = authoring.AccelerationTime,
                    BrakingTime = authoring.BrakingTime,
                    TurnSpeed = math.radians(authoring.TurnSpeed),
                    PushDistance = authoring.PushDistance,
                    PushSpeed = authoring.PushSpeed,
                    PushRecoil = authoring.PushRecoil
                });
                AddComponent(entity, mass);
                AddComponent<PhysicsVelocity>(entity);
                AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
            }
        }
    }
}
