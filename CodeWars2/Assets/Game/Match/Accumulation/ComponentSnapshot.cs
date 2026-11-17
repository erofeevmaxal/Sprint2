using System.Collections.Generic;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;

namespace Sprint2.Match
{
    internal interface IComponentSnapshot
    {
        void Capture(EntityManager manager, bool robotsOnly);
        void Restore(EntityManager manager);
    }

    internal sealed class ComponentSnapshot<T> : IComponentSnapshot where T : unmanaged, IComponentData
    {
        private readonly Dictionary<Entity, T> values = new();

        public void Capture(EntityManager manager, bool robotsOnly)
        {
            using var query = robotsOnly
                ? manager.CreateEntityQuery(typeof(T), typeof(RobotIdentity))
                : manager.CreateEntityQuery(typeof(T));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
                values.TryAdd(entity, manager.GetComponentData<T>(entity));
        }

        public void Restore(EntityManager manager)
        {
            foreach (var pair in values)
                if (manager.Exists(pair.Key)) manager.SetComponentData(pair.Key, pair.Value);
        }
    }
}
