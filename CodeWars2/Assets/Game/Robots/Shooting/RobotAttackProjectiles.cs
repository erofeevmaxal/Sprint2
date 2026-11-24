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
            var forward = math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
            int spread = attack.Kind == RobotKind.Spray ? 2 : 0;
            bool big = attack.Kind == RobotKind.Big;
            var splash = manager.GetComponentData<PaintProjectile>(weapon.BulletPrefab).SplashPrefab;
            for (int line = -spread; line <= spread; line++)
            {
                var bullet = commands.Instantiate(weapon.BulletPrefab);
                commands.SetComponent(bullet, LocalTransform.FromPositionRotationScale(
                    new float3(pose.Position.xy, -0.3f), quaternion.identity, big ? 0.7f : 0.32f));
                commands.SetComponent(bullet, new PaintProjectile
                {
                    Source = robot,
                    SplashPrefab = splash,
                    Direction = RobotShotPattern.Direction(forward, line),
                    Speed = weapon.BulletSpeed,
                    WallStrength = 1,
                    Damage = attack.Damage * (big ? 3 : 1),
                    PaintRadius = big ? 1 : 0
                });
                commands.SetComponent(bullet, new ColorAffiliation { Color = color });
            }
        }
    }
}
