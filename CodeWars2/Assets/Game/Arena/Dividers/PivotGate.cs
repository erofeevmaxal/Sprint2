using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena
{
    public struct ArenaDivider : IComponentData { }

    public struct PivotGate : IComponentData
    {
        public bool Horizontal;
        public float RemainingAngle;

        public void Push(float2 fromPivot, float2 direction)
        {
            if (RemainingAngle != 0) return;

            float torque = fromPivot.x * direction.y - fromPivot.y * direction.x;
            RemainingAngle = torque < 0 ? -math.PIHALF : math.PIHALF;
            Horizontal = !Horizontal;
        }
    }
}
