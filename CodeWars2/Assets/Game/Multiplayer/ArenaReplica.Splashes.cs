using System.Collections.Generic;
using System.IO;
using Sprint2.Affiliation;
using Sprint2.WorldObjects.Paint;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Multiplayer
{
    internal sealed partial class ArenaReplica
    {
        private readonly List<(PaintBurst Burst, PaintSplash Drop)> particles = new();
        private readonly List<(LocalTransform Pose, ColorAffiliation Team)> visibleDrops = new();

        private void WriteSplashes(BinaryWriter writer)
        {
            if (!manager.HasBuffer<PaintBurst>(match))
            {
                writer.Write(0);
                return;
            }

            var bursts = manager.GetBuffer<PaintBurst>(match);
            writer.Write(bursts.Length);
            foreach (var burst in bursts) writer.Put(burst);
            bursts.Clear();
        }

        private void ReadSplashes(BinaryReader reader, bool newRound)
        {
            if (newRound) particles.Clear();
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                var burst = reader.Take<PaintBurst>();
                var random = new Random { state = burst.Seed };
                for (int j = 0; j < PaintProjectileSplash.Count; j++)
                    particles.Add((burst, PaintProjectileSplash.NextDrop(ref random)));
            }
        }

        private void SampleSplashes(double time)
        {
            visibleDrops.Clear();
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var (burst, drop) = particles[i];
                float age = (float)(time - burst.Time);
                if (age < 0) continue;
                if (age >= drop.Duration)
                {
                    particles[i] = particles[^1];
                    particles.RemoveAt(particles.Count - 1);
                    continue;
                }

                // Integrate the same linear slowdown as PaintSplashSystem at the render time.
                float life = 1 - age / drop.Duration;
                var point = burst.Origin + drop.Velocity * (age * (1 + life) * 0.5f);
                var pose = LocalTransform.FromPositionRotationScale(new float3(point, -0.25f),
                    quaternion.identity, drop.Size * math.sqrt(life));
                visibleDrops.Add((pose, new ColorAffiliation { Color = burst.Color }));
            }
        }
    }
}
