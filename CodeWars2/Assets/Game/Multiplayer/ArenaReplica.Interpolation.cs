using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Multiplayer
{
    internal sealed partial class ArenaReplica
    {
        private readonly ArenaTimeline timeline = new();
        private ArenaFrame incoming;

        internal void Interpolate()
        {
            if (!timeline.Sample(world.Time.ElapsedTime, out var a, out var b, out float t)) return;

            foreach (var (entity, from) in a.Poses)
            {
                if (!manager.Exists(entity)) continue;
                var pose = b.Poses.TryGetValue(entity, out var to) ? ArenaFrame.Blend(from, to, t) : from;
                if (Get<LocalTransform>(entity).Equals(pose)) continue;

                manager.SetComponentData(entity, pose);
                if (manager.HasBuffer<WallShapeTriangle>(entity))
                    WallGeometrySystem.UpdateFootprint(pose, manager.GetBuffer<WallShapeTriangle>(entity, true),
                        manager.GetBuffer<Arena.ArenaWallTriangle>(entity));
            }

            SampleSplashes(math.lerp(a.SimulationTime, b.SimulationTime, t));
            ApplyEffects(a, b, t, bullets, bulletPrefab, false);
            ApplyEffects(a, b, t, splashes, splashPrefab, true);
        }

        private void ApplyEffects(ArenaFrame a, ArenaFrame b, float t, List<Entity> pool, Entity prefab, bool splash)
        {
            var effects = splash ? visibleDrops : a.Bullets;
            if (pool.Count > effects.Count)
            {
                int count = pool.Count - effects.Count;
                var expired = new NativeArray<Entity>(count, Allocator.Temp);
                for (int i = 0; i < count; i++) expired[i] = pool[effects.Count + i];
                manager.DestroyEntity(expired);
                expired.Dispose();
                pool.RemoveRange(effects.Count, count);
            }
            else if (pool.Count < effects.Count)
            {
                using var added = manager.Instantiate(prefab, effects.Count - pool.Count, Allocator.Temp);
                if (splash) manager.AddComponent<ColorAffiliation>(added);
                foreach (var e in added) pool.Add(e);
            }

            for (int i = 0; i < effects.Count; i++)
            {
                var (pose, team) = effects[i];
                if (!splash && i < a.BulletIds.Count && b.BulletPoses.TryGetValue(a.BulletIds[i], out var next))
                    pose = ArenaFrame.Blend(pose, next, t);

                manager.SetComponentData(pool[i], pose);
                if (Get<ColorAffiliation>(pool[i]).Color != team.Color) manager.SetComponentData(pool[i], team);
            }
        }
    }
}
