using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    [DisableAutoCreation]
    public partial class PaintRefillSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var source in SystemAPI.Query<RefRW<PaintSource>>())
            {
                source.ValueRW.Amount = math.min(source.ValueRO.Capacity,
                    source.ValueRO.Amount + source.ValueRO.RefillPerSecond * SystemAPI.Time.DeltaTime);
                source.ValueRW.RoundReset = false;
            }
        }
    }
}
