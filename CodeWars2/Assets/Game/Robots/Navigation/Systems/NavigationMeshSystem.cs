using Unity.Entities;
using System.Collections.Generic;
using Sprint2.WorldObjects.Walls;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    [DisableAutoCreation]
    public partial class NavigationMeshSystem : SystemBase
    {
        private NavMeshDataInstance instance;
        private NavMeshData current;
        private NavMeshData source;
        private ArenaNavigationSources sources;
        private readonly Dictionary<Entity, LocalTransform> previous = new Dictionary<Entity, LocalTransform>();
        private double nextUpdate;

        protected override void OnCreate() => RequireForUpdate<ArenaNavigation>();

        protected override void OnUpdate()
        {
            var navigation = SystemAPI.GetSingleton<ArenaNavigation>();
            var data = navigation.Data.Value;
            if (data != source)
            {
                if (instance.valid) instance.Remove();
                if (current != null) Object.DestroyImmediate(current);
                source = data;
                current = data == null ? null : Object.Instantiate(data);
                if (current != null) instance = NavMesh.AddNavMeshData(current);
                previous.Clear();
                nextUpdate = 0;
            }
            if (current == null || navigation.Floor.Value == null || SystemAPI.Time.ElapsedTime < nextUpdate) return;
            nextUpdate = SystemAPI.Time.ElapsedTime + 0.25;
            bool changed = false;
            int count = 0;
            foreach (var (pose, entity) in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<WallShapeTriangle>().WithEntityAccess())
            {
                count++;
                if (!previous.TryGetValue(entity, out var old) || math.distancesq(old.Position, pose.ValueRO.Position) > 0.01f
                    || math.abs(math.dot(old.Rotation.value, pose.ValueRO.Rotation.value)) < 0.9999f
                    || old.Scale != pose.ValueRO.Scale) changed = true;
            }
            if (!changed && count == previous.Count) return;
            previous.Clear();
            foreach (var (pose, entity) in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<WallShapeTriangle>().WithEntityAccess())
                previous[entity] = pose.ValueRO;
            sources ??= new ArenaNavigationSources();
            sources.Rebuild(EntityManager, current, navigation.Floor.Value);
        }

        protected override void OnDestroy()
        {
            if (instance.valid) instance.Remove();
            if (current != null) Object.DestroyImmediate(current);
            sources?.Dispose();
        }
    }
}
