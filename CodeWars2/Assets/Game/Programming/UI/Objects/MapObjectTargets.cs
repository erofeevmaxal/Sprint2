using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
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
            internal readonly Vector2 Center;
            internal readonly float Radius;
            internal readonly string Label;

            internal Target(Vector2 center, float radius, string label)
            {
                Center = center;
                Radius = radius;
                Label = label;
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
            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                int id = manager.GetComponentData<ObjectReferenceId>(entity).Value;
                if (id == 0) continue;

                var pose = manager.GetComponentData<LocalTransform>(entity);
                bool isWorldObject = manager.HasComponent<WorldObject>(entity);
                float radius = manager.HasComponent<ModulePickup>(entity)
                    ? manager.GetComponentData<ModulePickup>(entity).Radius
                    : isWorldObject ? 1.2f * pose.Scale : 0.8f;
                string label = manager.HasComponent<RobotIdentity>(entity) ? "Робот" :
                    isWorldObject ? ObjectLabel(manager.GetComponentData<WorldObject>(entity).Type) : "Объект";
                targets[id] = new Target(new Vector2(pose.Position.x, pose.Position.y), radius, label);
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
                if (distance > target.Radius * target.Radius || distance >= best) continue;

                selected = pair.Key;
                best = distance;
            }
            return selected;
        }

        private static string ObjectLabel(WorldObjectType type) => type switch
        {
            WorldObjectType.MovablePoi => "Кружок",
            WorldObjectType.PlayerBase => "База",
            WorldObjectType.Module => "Модуль",
            _ => "Постройка"
        };
    }
}
