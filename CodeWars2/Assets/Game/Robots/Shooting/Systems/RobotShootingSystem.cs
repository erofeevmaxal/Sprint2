using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.Match;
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
        protected override void OnUpdate()
        {
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            double now = SystemAPI.Time.ElapsedTime;
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (attack, color, pose, entity) in SystemAPI.Query<RefRW<RobotAttack>,
                         RefRO<ColorAffiliation>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                ref var state = ref attack.ValueRW;
                if (now >= state.RechargeAt)
                    state.Paint = math.min(state.MaxPaint, state.Paint + dt * state.Recharge);
                if (now < state.StunnedUntil) continue;

                if (state.FireRequested)
                {
                    state.FireRequested = false;
                    state.Aim = math.rotate(pose.ValueRO.Rotation, new float3(0, -1, 0)).xy;
                    state.BurstLeft = math.max(1, state.BurstCount);
                    state.NextBulletAt = now;
                }
                if (state.BurstLeft == 0 || now < state.NextBulletAt) continue;

                var weapon = EntityManager.GetComponentData<RobotWeapon>(entity);
                RobotAttackProjectiles.Fire(commands, EntityManager, entity, weapon, state,
                    color.ValueRO.Color, pose.ValueRO);
                state.BurstLeft--;
                if (state.BurstLeft == 0 && SystemAPI.TryGetSingletonRW<ArenaEvents>(out var events) &&
                    EntityManager.HasComponent<RobotIdentity>(entity))
                    events.ValueRW.CompletedAttackPlayers |= 1 << EntityManager.GetComponentData<RobotIdentity>(entity).Player;

                state.NextBulletAt += state.BurstInterval;
            }

            foreach (var (weaponRef, poseRef, affiliation, entity) in
                     SystemAPI.Query<RefRW<RobotWeapon>, RefRW<LocalTransform>,
                         RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                if (RobotAttack.IsStunned(EntityManager, entity, now)) continue;
                var weapon = weaponRef.ValueRO;
                if (weapon.SalvosLeft == 0 && !weapon.Continuous && !weapon.SingleRequested) continue;
                if (!RobotPaint.TryRead(EntityManager, entity, out var reserve)) continue;
                var effects = UpgradeEffects.Read(EntityManager, entity);
                if (weapon.SalvosLeft > 0)
                {
                    if (now >= weapon.NextSalvoAt && reserve.Amount + 0.00001f >= effects.ShotCost)
                    {
                        RobotShotPattern.Fire(commands, EntityManager, entity, poseRef.ValueRO.Position.xy,
                            affiliation.ValueRO.Color, weapon, effects, ref reserve);
                        reserve.Store(EntityManager, entity);
                        weapon.SalvosLeft--;
                        weapon.NextSalvoAt = now + RobotShotPattern.SalvoInterval;
                    }
                    weaponRef.ValueRW = weapon;
                    continue;
                }
                if (affiliation.ValueRO.Color == AffiliationColor.Neutral)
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

                if (aligned && now >= weapon.ReadyAt && reserve.Amount + 0.00001f >= effects.ShotCost)
                {
                    weapon.BurstDirection = math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
                    RobotShotPattern.Fire(commands, EntityManager, entity, pose.Position.xy,
                        affiliation.ValueRO.Color, weapon, effects, ref reserve);
                    reserve.Store(EntityManager, entity);
                    weapon.SalvosLeft = effects.ExtraBullets;
                    weapon.NextSalvoAt = now + RobotShotPattern.SalvoInterval;
                    weapon.ReadyAt = now + weapon.Cooldown;
                    weapon.ShotsFired++;
                    weapon.SingleRequested = false;
                }

                weaponRef.ValueRW = weapon;
            }
            commands.Playback(EntityManager);
        }
    }
}
