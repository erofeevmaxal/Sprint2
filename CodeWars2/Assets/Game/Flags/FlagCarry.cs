using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.Flags
{
    public static class FlagCarry
    {
        public static void Drop(EntityManager manager, Entity carrier, NativeArray<Entity> entities)
        {
            foreach (var entity in entities)
            {
                if (!manager.HasComponent<FlagState>(entity)) continue;
                var flag = manager.GetComponentData<FlagState>(entity);
                if (flag.Carrier != carrier) continue;

                flag.Carrier = Entity.Null;
                flag.DroppedBy = carrier;
                var transform = manager.GetComponentData<LocalTransform>(entity);
                transform.Position = manager.GetComponentData<LocalTransform>(carrier).Position;
                transform.Position.y = flag.Home.y;
                manager.SetComponentData(entity, flag);
                manager.SetComponentData(entity, transform);
            }
        }
    }
}
