using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.Players
{
    // Registered explicitly in GameSystemGroups.
    [DisableAutoCreation]
    [BurstCompile]
    public partial struct SquarePatrolSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float delta = SystemAPI.Time.DeltaTime;
            foreach (var (patrol, transform) in SystemAPI.Query<RefRW<SquarePatrol>, RefRW<LocalTransform>>())
            {
                ref SquarePatrol route = ref patrol.ValueRW;
                route.Distance = (route.Distance + delta * route.Speed) % (route.Side * 4f);
                transform.ValueRW.Position = SquareRoute.Position(route.Origin, route.Side, route.Distance);
            }
        }
    }
}
