using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Equipment
{
    public static class ModuleEquipment
    {
        public static bool TryEquip(EntityManager manager, Entity robot, Entity target, double now, bool replace)
        {
            if (target == Entity.Null || !manager.HasComponent<ModulePickup>(target) ||
                !manager.HasComponent<RobotEquipment>(robot)) return false;

            var equipment = manager.GetComponentData<RobotEquipment>(robot);
            var pickup = manager.GetComponentData<ModulePickup>(target);
            if (pickup.Collected || pickup.Kind == ModuleKind.None ||
                (!replace && (equipment.AutoPickupDisabled || equipment.Kind != ModuleKind.None))) return false;

            var pose = manager.GetComponentData<LocalTransform>(target);
            var robotPosition = manager.GetComponentData<LocalTransform>(robot).Position;
            if (math.distancesq(robotPosition.xy, pose.Position.xy) > pickup.Radius * pickup.Radius) return false;

            if (manager.Exists(equipment.Pickup)) Drop(manager, equipment.Pickup, pose.Position);
            pickup.Collected = true;
            pickup.CollectedAt = now;
            pickup.SavedReference = manager.GetComponentData<ObjectReferenceId>(target).Value;
            manager.SetComponentData(target, pickup);
            manager.SetComponentData(target, new ObjectReferenceId());
            equipment.Kind = pickup.Kind;
            equipment.Pickup = target;
            equipment.UntilPaint = 0;
            manager.SetComponentData(robot, equipment);
            return true;
        }

        private static void Drop(EntityManager manager, Entity entity, float3 position)
        {
            var pickup = manager.GetComponentData<ModulePickup>(entity);
            var pose = manager.GetComponentData<LocalTransform>(entity);
            pickup.Collected = false;
            pose.Position = position;
            manager.SetComponentData(entity, pickup);
            manager.SetComponentData(entity, pose);
            manager.SetComponentData(entity, new ObjectReferenceId { Value = pickup.SavedReference });
        }
    }
}
