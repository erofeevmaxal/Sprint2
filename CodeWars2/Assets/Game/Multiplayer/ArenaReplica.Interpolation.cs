using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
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

            ApplyEffects(a, b, t, bullets, bulletPrefab, false);
            ApplyEffects(a, b, t, splashes, splashPrefab, true);
        }

        private void ApplyEffects(ArenaFrame a, ArenaFrame b, float t, List<Entity> pool, Entity prefab, bool splash)
        {
            var effects = splash ? a.Splashes : a.Bullets;
            while (pool.Count > effects.Count)
            {
                manager.DestroyEntity(pool[^1]);
                pool.RemoveAt(pool.Count - 1);
            }

            for (int i = 0; i < effects.Count; i++)
            {
                if (i == pool.Count)
                {
                    var e = manager.Instantiate(prefab);
                    if (splash) manager.AddComponent<ColorAffiliation>(e);
                    pool.Add(e);
                }

                var (pose, team) = effects[i];
                if (!splash && i < a.BulletIds.Count && b.BulletPoses.TryGetValue(a.BulletIds[i], out var next))
                    pose = ArenaFrame.Blend(pose, next, t);

                manager.SetComponentData(pool[i], pose);
                manager.SetComponentData(pool[i], team);
            }
        }
    }
}
