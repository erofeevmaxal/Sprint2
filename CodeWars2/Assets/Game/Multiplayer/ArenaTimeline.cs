using System.Collections.Generic;
using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Multiplayer
{
    internal sealed class ArenaFrame
    {
        internal double Time, SimulationTime;
        internal readonly Dictionary<Entity, LocalTransform> Poses = new();
        internal readonly List<(LocalTransform Pose, ColorAffiliation Team)> Bullets = new();
        internal readonly List<long> BulletIds = new();
        internal readonly Dictionary<long, LocalTransform> BulletPoses = new();

        internal void Reset(double time)
        {
            Time = time;
            Poses.Clear();
            Bullets.Clear();
            BulletIds.Clear();
            BulletPoses.Clear();
        }

        internal static LocalTransform Blend(LocalTransform a, LocalTransform b, float t)
        {
            a.Position = math.lerp(a.Position, b.Position, t);
            a.Rotation = math.slerp(a.Rotation, b.Rotation, t);
            a.Scale = math.lerp(a.Scale, b.Scale, t);
            return a;
        }
    }

    internal sealed class ArenaTimeline
    {
        private readonly ArenaFrame[] frames = new ArenaFrame[10];
        private int start, count;
        private double offset, delay, lastArrival, jitter, interval, playhead;

        private ArenaFrame At(int index) => frames[(start + index) % frames.Length];

        internal ArenaFrame Push(double time, double now, bool reset)
        {
            double gap = count == 0 ? 0 : time - At(count - 1).Time;
            if (reset || gap <= 0 || gap > 0.5)
            {
                count = 0;
                offset = now - time;
                delay = 0.1;
                playhead = time;
                interval = 1.0 / 15;
                jitter = 0;
            }
            else
            {
                // Follow clock drift slowly. A late packet must not rewind the arena.
                offset = math.min(now - time, offset + gap * 0.01);
                interval += (gap - interval) * 0.1;
                jitter += (math.abs(now - lastArrival - gap) - jitter) * 0.125;
                double target = math.clamp(1.5 * interval + 2 * jitter, 0.05, 0.18);
                if (count > 1) delay += math.clamp(target - delay, -gap * 0.05, gap * 0.15);
            }
            lastArrival = now;

            if (count == frames.Length) DropFirst();
            int index = (start + count++) % frames.Length;
            var frame = frames[index] ??= new ArenaFrame();
            frame.Reset(time);
            return frame;
        }

        private void DropFirst()
        {
            start = (start + 1) % frames.Length;
            count--;
        }

        internal bool Sample(double now, out ArenaFrame a, out ArenaFrame b, out float t)
        {
            double time = playhead = math.max(playhead, now - offset - delay);
            while (count > 1 && At(1).Time <= time) DropFirst();

            a = count > 0 ? At(0) : null;
            b = count > 1 ? At(1) : a;
            t = a == b ? 0 : (float)math.saturate((time - a.Time) / (b.Time - a.Time));
            return a != null;
        }
    }
}
