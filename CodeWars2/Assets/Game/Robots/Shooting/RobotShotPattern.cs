using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Robots.Shooting
{
    public static class RobotShotPattern
    {
        public const float SalvoInterval = 0.1f;
        public const float LayerSpacing = 0.28f;
        public const float SpreadDegrees = 6;

        public static float2 Direction(float2 forward, int line)
        {
            float angle = math.radians(line * SpreadDegrees);
            math.sincos(angle, out float sine, out float cosine);
            return new float2(forward.x * cosine - forward.y * sine, forward.x * sine + forward.y * cosine);
        }

        public static void Fire(EntityCommandBuffer commands, EntityManager manager, Entity robot,
            float2 position, AffiliationColor color, in RobotWeapon weapon, in UpgradeEffects effects, ref RobotPaint paint)
        {
            int pairs = math.min(2, effects.SidePairs);
            // Emit the centre first, then alternating left/right spray lines.
            for (int index = 0; index < 1 + pairs * 2; index++)
            {
                int line = index == 0 ? 0 : (index + 1) / 2 * (index % 2 == 1 ? -1 : 1);
                var direction = Direction(weapon.BurstDirection, line);
                var side = new float2(-direction.y, direction.x);

                for (int layer = 0; layer < effects.Layers; layer++)
                {
                    if (paint.Amount + 0.00001f < effects.ShotCost) return;
                    float offset = (layer - (effects.Layers - 1) * 0.5f) * LayerSpacing;
                    var bullet = commands.Instantiate(weapon.BulletPrefab);
                    commands.SetComponent(bullet, LocalTransform.FromPositionRotationScale(
                        new float3(position + side * offset, -0.3f), quaternion.identity, 0.16f));
                    commands.SetComponent(bullet, new PaintProjectile
                    {
                        Source = robot,
                        SplashPrefab = manager.GetComponentData<PaintProjectile>(weapon.BulletPrefab).SplashPrefab,
                        Direction = direction,
                        Speed = weapon.BulletSpeed,
                        Remaining = weapon.BurstRange,
                        BouncesLeft = effects.Bounces,
                        WallStrength = effects.WallStrength
                    });
                    commands.SetComponent(bullet, new ColorAffiliation { Color = color });
                    paint.Amount = math.max(0, paint.Amount - effects.ShotCost);
                }
            }
        }
    }
}
