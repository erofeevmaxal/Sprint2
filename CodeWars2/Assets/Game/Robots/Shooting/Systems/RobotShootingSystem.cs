using Sprint2.Affiliation;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots.Shooting
{
    [DisableAutoCreation]
    public partial class RobotShootingSystem : SystemBase
    {
        private Random random = new Random(0x75f1a3b9);

        protected override void OnUpdate()
        {
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            double now = SystemAPI.Time.ElapsedTime;
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (weaponRef, paint, poseRef, affiliation, entity) in
                     SystemAPI.Query<RefRW<RobotWeapon>, RefRW<RobotPaint>, RefRW<LocalTransform>,
                         RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                var weapon = weaponRef.ValueRO;
                if (!weapon.Continuous && !weapon.SingleRequested) continue;
                if (paint.ValueRO.Amount < 1 || affiliation.ValueRO.Color == AffiliationColor.Neutral)
                {
                    weapon.Continuous = false;
                    weapon.SingleRequested = false;
                    weapon.Target = Entity.Null;
                    weapon.AimAtPosition = false;
                    weaponRef.ValueRW = weapon;
                    continue;
                }

                bool aiming = weapon.AimAtPosition || weapon.Target != Entity.Null;
                if (weapon.Target != Entity.Null)
                {
                    if (!EntityManager.HasComponent<LocalTransform>(weapon.Target))
                    {
                        weapon.Continuous = false;
                        weapon.SingleRequested = false;
                        weapon.Target = Entity.Null;
                        weapon.AimAtPosition = false;
                        weaponRef.ValueRW = weapon;
                        continue;
                    }
                    weapon.Position = EntityManager.GetComponentData<LocalTransform>(weapon.Target).Position.xy;
                }

                var pose = poseRef.ValueRO;
                bool aligned = true;
                if (aiming)
                {
                    var offset = weapon.Position - pose.Position.xy;
                    float remaining = math.radians(TurnIntentSystem.ClockwiseDegreesTo(pose.Rotation, offset));
                    float step = EntityManager.GetComponentData<RobotMotion>(entity).TurnSpeed * dt;
                    pose.Rotation = math.mul(pose.Rotation, quaternion.RotateZ(-math.clamp(remaining, -step, step)));
                    poseRef.ValueRW = pose;
                    aligned = math.abs(remaining) <= step + 0.001f;
                    var velocity = EntityManager.GetComponentData<PhysicsVelocity>(entity);
                    velocity.Angular = float3.zero;
                    EntityManager.SetComponentData(entity, velocity);

                    if (aligned)
                    {
                        weapon.Target = Entity.Null;
                        weapon.AimAtPosition = false;
                    }
                }

                if (aligned && now >= weapon.ReadyAt)
                {
                    var direction = math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
                    int range = weapon.RandomRange ? random.NextInt(1, weapon.MaximumRange + 1) : weapon.Range;
                    var bullet = commands.Instantiate(weapon.BulletPrefab);
                    // Start at the robot centre and ignore its body during collision tests.
                    commands.SetComponent(bullet, LocalTransform.FromPositionRotationScale(
                        new float3(pose.Position.xy, -0.3f), pose.Rotation, 0.16f));
                    commands.SetComponent(bullet, new PaintProjectile
                    {
                        Source = entity,
                        SplashPrefab = EntityManager.GetComponentData<PaintProjectile>(weapon.BulletPrefab).SplashPrefab,
                        Direction = direction,
                        Speed = weapon.BulletSpeed,
                        Remaining = range
                    });
                    commands.SetComponent(bullet, new ColorAffiliation { Color = affiliation.ValueRO.Color });
                    paint.ValueRW.Amount -= 1;
                    weapon.ReadyAt = now + weapon.Cooldown;
                    weapon.ShotsFired++;
                    weapon.SingleRequested = false;
                    if (paint.ValueRO.Amount < 1) weapon.Continuous = false;
                }

                weaponRef.ValueRW = weapon;
            }
            commands.Playback(EntityManager);
        }
    }
}
