using Sprint2.Affiliation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    internal static class PaintProjectileSplash
    {
        internal const int Count = 9;

        internal static PaintSplash NextDrop(ref Random random)
        {
            float duration = random.NextFloat(0.18f, 0.36f);
            float size = random.NextFloat(0.07f, 0.16f);
            return new PaintSplash
            {
                Velocity = random.NextFloat2Direction() * random.NextFloat(0.8f, 3),
                Duration = duration, TimeLeft = duration, Size = size
            };
        }

        public static void Spawn(EntityCommandBuffer commands, Entity prefab, float2 impact,
            AffiliationColor color, ref Random random, DynamicBuffer<PaintBurst> bursts, double time)
        {
            if (prefab == Entity.Null) return;
            if (bursts.IsCreated)
                bursts.Add(new PaintBurst { Time = time, Origin = impact, Seed = random.state, Color = color });

            // Clone the first drop with its color and splash components already in place.
            var first = commands.Instantiate(prefab);
            commands.AddComponent(first, new ColorAffiliation { Color = color });
            commands.AddComponent<PaintSplash>(first);
            using var copies = new NativeArray<Entity>(Count - 1, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            commands.Instantiate(first, copies);

            for (int i = 0; i <= copies.Length; i++)
            {
                var particle = i == 0 ? first : copies[i - 1];
                var drop = NextDrop(ref random);
                commands.SetComponent(particle, LocalTransform.FromPositionRotationScale(
                    new float3(impact, -0.25f), quaternion.identity, drop.Size));
                commands.SetComponent(particle, drop);
            }
        }
    }
}
