using Sprint2.WorldObjects.Selection;
using Sprint2.Robots;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Equipment
{
    public static class ModuleEquipment
    {
        public static bool TryCollect(EntityManager manager, Entity robot, Entity target, double now, bool explicitPickup)
        {
            if (target == Entity.Null || !manager.HasComponent<ModulePickup>(target) ||
                !manager.HasComponent<RobotEquipment>(robot) || !manager.HasBuffer<CollectedUpgrade>(robot)) return false;

            var equipment = manager.GetComponentData<RobotEquipment>(robot);
            var pickup = manager.GetComponentData<ModulePickup>(target);
            if (pickup.Collected || pickup.Kind == ModuleKind.None ||
                (!explicitPickup && equipment.AutoPickupDisabled)) return false;

            var pose = manager.GetComponentData<LocalTransform>(target);
            var robotPosition = manager.GetComponentData<LocalTransform>(robot).Position;
            if (math.distancesq(robotPosition.xy, pose.Position.xy) > pickup.Radius * pickup.Radius) return false;

            pickup.Collected = true;
            pickup.CollectedAt = now;
            if (manager.HasComponent<PhysicsCollider>(target))
            {
                manager.SetComponentData(target, new PhysicsCollider());
            }
            manager.SetComponentData(target, pickup);
            manager.SetComponentData(target, new ObjectReferenceId());
            manager.GetBuffer<CollectedUpgrade>(robot).Add(new CollectedUpgrade { Kind = pickup.Kind });
            if (pickup.Kind == ModuleKind.PaintStorage && manager.HasComponent<RobotPaint>(robot))
            {
                var paint = manager.GetComponentData<RobotPaint>(robot);
                if (paint.BaseCapacity <= 0) paint.BaseCapacity = paint.Capacity;
                paint.Capacity = paint.BaseCapacity * (1 + 0.3f * UpgradeEffects.Read(manager, robot).Storage);
                manager.SetComponentData(robot, paint);
            }
            return true;
        }
    }
}
