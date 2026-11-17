using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects
{
    public static class BuildingInteraction
    {
        public const float Range = 3;

        public static bool IsAvailable(EntityManager manager, Entity robot, Entity building)
        {
            if (!manager.HasComponent<WorldObject>(building) ||
                !ArenaPlacement.IsBuilding(manager.GetComponentData<WorldObject>(building).Type) ||
                !manager.HasComponent<LocalTransform>(building) || !manager.HasComponent<LocalTransform>(robot))
                return false;

            return math.distancesq(manager.GetComponentData<LocalTransform>(robot).Position.xy,
                manager.GetComponentData<LocalTransform>(building).Position.xy) <= Range * Range;
        }
    }
}
