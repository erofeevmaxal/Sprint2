using Sprint2.Balance;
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
        public TextAsset Config;
        [Range(0, 1)] public int Player;
        [Min(0)] public int Slot;
        public AffiliationColor Color = AffiliationColor.Blue;
        public TextAsset ShootingConfig;
        public GameObject BulletPrefab;
        public RobotKind Kind;
        public bool Legacy;

        private void Update() => ArenaPlacement.SnapInScene(transform, 1);

        private sealed class RobotBaker : Baker<RobotBodyAuthoring>
        {
            public override void Bake(RobotBodyAuthoring authoring)
            {
                var balance = BalanceConfig.Read<RobotBalance>(this, authoring.Config);
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                var mass = PhysicsMass.CreateDynamic(MassProperties.UnitSphere, balance.Mass);
                mass.InverseInertia = float3.zero;

                AddComponent(entity, new RobotIdentity { Player = authoring.Player, Slot = authoring.Slot });
                AddComponent(entity, new RobotHome
                {
                    Pose = Unity.Transforms.LocalTransform.FromPositionRotation(
                        authoring.transform.position, authoring.transform.rotation)
                });
                AddComponent(entity, new WorldObject { Type = WorldObjectType.Robot });
                AddComponent(entity, CombatHealth.Full(balance.Health));
                AddComponent(entity, new RobotAttack
                {
                    Kind = authoring.Kind,
                    Legacy = authoring.Legacy,
                    BlockedAt = double.NegativeInfinity,
                    Stamina = balance.MaxStamina,
                    MaxStamina = balance.MaxStamina,
                    Recharge = balance.AttackRecharge,
                    Cost = balance.AttackCost,
                    Cooldown = balance.AttackCooldown,
                    Damage = balance.AttackDamage,
                    DamageMultiplier = balance.AttackDamageMultiplier,
                    SpreadPairs = balance.AttackSpreadPairs,
                    ProjectileScale = balance.AttackProjectileScale,
                    PaintRadius = balance.AttackPaintRadius,
                    SpreadDegrees = balance.AttackSpreadDegrees,
                    BurstCount = balance.BurstCount,
                    BurstInterval = balance.BurstInterval,
                    Healing = balance.Healing,
                    StunSeconds = balance.StunSeconds,
                    SpringDistance = balance.SpringDistance,
                    ShieldSeconds = balance.ShieldSeconds,
                    ShieldRadius = balance.ShieldRadius
                });
                AddComponent(entity, new ObjectReferenceId { Value = 10000 + authoring.Player * 100 + authoring.Slot });
                AddComponent(entity, new ColorAffiliation { Color = authoring.Color });
                AddComponent(entity, new RobotPaint
                {
                    Amount = balance.PaintCapacity,
                    Capacity = balance.PaintCapacity,
                    BaseCapacity = balance.PaintCapacity,
                    RefillPerSecond = balance.PaintRefillPerSecond
                });
                AddComponent<RobotEquipment>(entity);
                AddBuffer<CollectedUpgrade>(entity);
                if (authoring.ShootingConfig != null)
                {
                    var config = BalanceConfig.Read<ShootingBalance>(this, authoring.ShootingConfig);
                    AddComponent(entity, new RobotWeapon
                    {
                        BulletPrefab = GetEntity(authoring.BulletPrefab, TransformUsageFlags.Dynamic),
                        Cooldown = config.Cooldown,
                        BulletSpeed = config.BulletSpeed * balance.ProjectileSpeedMultiplier,
                        SpreadDegrees = config.SpreadDegrees
                    });
                }
                AddComponent(entity, new RobotMotion
                {
                    Radius = GetComponent<UnityEngine.SphereCollider>().radius,
                    Speed = balance.Speed,
                    AccelerationTime = balance.AccelerationTime,
                    BrakingTime = balance.BrakingTime,
                    TurnSpeed = math.radians(balance.TurnSpeed),
                    PushDistance = balance.PushDistance,
                    PushSpeed = balance.PushSpeed,
                    PushRecoil = balance.PushRecoil
                });
                AddComponent(entity, mass);
                AddComponent<PhysicsVelocity>(entity);
                AddComponent<PhysicsDamping>(entity);
                AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
            }
        }
    }
}
