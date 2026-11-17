using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    internal static class PaintProjectileSplash
    {
        public static void Spawn(EntityCommandBuffer commands, Entity prefab, float2 impact,
            AffiliationColor color, ref Random random)
        {
            if (prefab == Entity.Null) return;

            for (int i = 0; i < 9; i++)
            {
                float duration = random.NextFloat(0.18f, 0.36f);
                float size = random.NextFloat(0.07f, 0.16f);
                var particle = commands.Instantiate(prefab);
                commands.SetComponent(particle, LocalTransform.FromPositionRotationScale(
                    new float3(impact, -0.25f), quaternion.identity, size));
                commands.AddComponent(particle, new ColorAffiliation { Color = color });
                commands.AddComponent(particle, new PaintSplash
                {
                    Velocity = random.NextFloat2Direction() * random.NextFloat(0.8f, 3),
                    Duration = duration,
                    TimeLeft = duration,
                    Size = size
                });
            }
        }
    }
}
