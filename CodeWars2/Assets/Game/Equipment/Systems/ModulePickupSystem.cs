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
            foreach (var (pickup, pose, reference) in
                     SystemAPI.Query<RefRW<ModulePickup>, RefRO<LocalTransform>, RefRW<ObjectReferenceId>>())
            {
                if (pickup.ValueRO.Collected || pickup.ValueRO.Kind == ModuleKind.None) continue;

                Entity nearest = Entity.Null;
                float bestDistance = pickup.ValueRO.Radius * pickup.ValueRO.Radius;

                foreach (var (equipment, robotPose, robot) in
                         SystemAPI.Query<RefRO<RobotEquipment>, RefRO<LocalTransform>>().WithEntityAccess())
                {
                    if (equipment.ValueRO.Kind != ModuleKind.None) continue;
                    float distance = math.distancesq(pose.ValueRO.Position.xy, robotPose.ValueRO.Position.xy);
                    if (distance >= bestDistance) continue;
                    nearest = robot;
                    bestDistance = distance;
                }

                if (nearest == Entity.Null) continue;
                EntityManager.SetComponentData(nearest, new RobotEquipment { Kind = pickup.ValueRO.Kind });
                pickup.ValueRW.Collected = true;
                pickup.ValueRW.CollectedAt = SystemAPI.Time.ElapsedTime;
                reference.ValueRW.Value = 0;
            }
        }
    }
}
