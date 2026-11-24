using Sprint2.Robots;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    [DisableAutoCreation]
    public partial class PaintRefillSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var paint in SystemAPI.Query<RefRW<RobotPaint>>())
            {
                paint.ValueRW.Amount = math.min(paint.ValueRO.Capacity,
                    paint.ValueRO.Amount + paint.ValueRO.RefillPerSecond * SystemAPI.Time.DeltaTime);
            }
        }
    }
}
