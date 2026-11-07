using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Equipment
{
    [DisableAutoCreation]
    public partial class ModulePickupSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (pickup, pose, item) in
                     SystemAPI.Query<RefRO<ModulePickup>, RefRO<LocalTransform>>().WithAll<ObjectReferenceId>().WithEntityAccess())
            {
                if (pickup.ValueRO.Collected || pickup.ValueRO.Kind == ModuleKind.None) continue;

                Entity nearest = Entity.Null;
                float bestDistance = pickup.ValueRO.Radius * pickup.ValueRO.Radius;

                foreach (var (equipment, robotPose, robot) in
                         SystemAPI.Query<RefRO<RobotEquipment>, RefRO<LocalTransform>>().WithEntityAccess())
                {
                    if (equipment.ValueRO.Kind != ModuleKind.None || equipment.ValueRO.AutoPickupDisabled) continue;
                    float distance = math.distancesq(pose.ValueRO.Position.xy, robotPose.ValueRO.Position.xy);
                    if (distance >= bestDistance) continue;
                    nearest = robot;
                    bestDistance = distance;
                }

                if (nearest == Entity.Null) continue;
                ModuleEquipment.TryEquip(EntityManager, nearest, item, SystemAPI.Time.ElapsedTime, false);
            }
        }
    }
}
