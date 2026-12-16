using Sprint2.Affiliation;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Robots.Shooting
{
    internal static class RobotAttackProjectiles
    {
        internal static void Fire(EntityCommandBuffer commands, EntityManager manager, Entity robot,
            RobotWeapon weapon, RobotAttack attack, AffiliationColor color, LocalTransform pose)
        {
            int burstLine = attack.BurstLeft - 1 - attack.BurstCount / 2;
            float radius = manager.GetComponentData<RobotMotion>(robot).Radius;
            int spread = attack.SpreadPairs;
            var splash = manager.GetComponentData<PaintProjectile>(weapon.BulletPrefab).SplashPrefab;
            for (int line = -spread; line <= spread; line++)
            {
                var bullet = commands.Instantiate(weapon.BulletPrefab);
                commands.SetComponent(bullet, LocalTransform.FromPositionRotationScale(
                    new float3(pose.Position.xy, -0.3f), quaternion.identity, attack.ProjectileScale));
                commands.SetComponent(bullet, new PaintProjectile
                {
                    Source = robot,
                    SplashPrefab = splash,
                    Direction = RobotShotPattern.Direction(attack.Aim, line + burstLine, attack.SpreadDegrees),
                    Speed = weapon.BulletSpeed,
                    WallStrength = 1,
                    Healing = attack.Healing,
                    MuzzleDistance = attack.Legacy ? 0 : radius,
                    Damage = attack.Damage * attack.DamageMultiplier,
                    PaintRadius = attack.PaintRadius
                });
                commands.SetComponent(bullet, new ColorAffiliation { Color = color });
            }
        }
    }
}
