using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Equipment;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Programming
{
    internal sealed class MapObjectTargets
    {
        internal readonly struct Target
        {
            internal Entity Entity { get; }
            internal readonly Vector2 Center;
            internal readonly float Radius;
            internal readonly string Label;
            private readonly ArenaWallTriangle[] triangles;

            internal Target(Entity entity, Vector2 center, float radius, string label, ArenaWallTriangle[] triangles = null)
            {
                Entity = entity;
                Center = center;
                Radius = radius;
                Label = label;
                this.triangles = triangles;
            }

            internal bool Contains(Vector2 point)
            {
                if (triangles == null) return (point - Center).sqrMagnitude <= Radius * Radius;
                foreach (var triangle in triangles)
                    if (ArenaFieldGeometry.ContainsPoint(triangle, new Unity.Mathematics.float2(point.x, point.y))) return true;
                return false;
            }
        }

        private readonly Dictionary<int, Target> targets = new Dictionary<int, Target>();
        private int lastFrame = -1;
        private World lastWorld;

        internal int Count => targets.Count;
        internal bool TryGet(int id, out Target target) => targets.TryGetValue(id, out target);

        internal void Refresh()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (lastWorld == world && lastFrame == Time.frameCount) return;

            lastWorld = world;
            lastFrame = Time.frameCount;
            targets.Clear();
            if (world == null || !world.IsCreated) return;

            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                int id = manager.GetComponentData<ObjectReferenceId>(entity).Value;
                if (id == 0) continue;

                var pose = manager.GetComponentData<LocalTransform>(entity);
                bool isWorldObject = manager.HasComponent<WorldObject>(entity);
                float radius = manager.HasComponent<ModulePickup>(entity)
                    ? manager.GetComponentData<ModulePickup>(entity).Radius
                    : manager.HasComponent<RobotIdentity>(entity) ? 0.8f : isWorldObject ? 1.2f * pose.Scale : 0.8f;
                string label = manager.HasComponent<RobotIdentity>(entity) ? "Робот" :
                    isWorldObject ? ObjectLabel(manager.GetComponentData<WorldObject>(entity).Type) : "Объект";
                ArenaWallTriangle[] footprint = null;
                var center = new Vector2(pose.Position.x, pose.Position.y);
                if (manager.HasBuffer<ArenaWallTriangle>(entity))
                {
                    var triangles = manager.GetBuffer<ArenaWallTriangle>(entity, true);
                    footprint = new ArenaWallTriangle[triangles.Length];
                    radius = 0;
                    for (int i = 0; i < triangles.Length; i++)
                    {
                        var triangle = footprint[i] = triangles[i];
                        radius = Mathf.Max(radius, Vector2.Distance(center, new Vector2(triangle.A.x, triangle.A.y)),
                            Vector2.Distance(center, new Vector2(triangle.B.x, triangle.B.y)),
                            Vector2.Distance(center, new Vector2(triangle.C.x, triangle.C.y)));
                    }
                }
                targets[id] = new Target(entity, center, radius, label, footprint);
            }
        }

        internal int Find(Vector2 location)
        {
            int selected = 0;
            float best = float.MaxValue;
            foreach (var pair in targets)
            {
                var target = pair.Value;
                float distance = (target.Center - location).sqrMagnitude;
                if (!target.Contains(location) || distance >= best) continue;

                selected = pair.Key;
                best = distance;
            }
            return selected;
        }

        private static string ObjectLabel(WorldObjectType type) => type switch
        {
            WorldObjectType.Wall => "Фигура (стена)",
            WorldObjectType.Module => "Апгрейд",
            _ => "Постройка"
        };
    }
}
