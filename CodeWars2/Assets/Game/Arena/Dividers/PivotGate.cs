using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena
{
    public enum GateInterior { Unrestricted, Left, Right }

    public struct ArenaDivider : IComponentData { }

    public struct PivotGate : IComponentData
    {
        public bool Horizontal;
        public GateInterior Interior;
        public float RemainingAngle;

        public void Push(float2 fromPivot, float2 direction)
        {
            if (RemainingAngle != 0) return;

            float torque = fromPivot.x * direction.y - fromPivot.y * direction.x;
            if (Interior != GateInterior.Unrestricted)
            {
                // Both stops are related by a half turn. Open clockwise and return along the same arc.
                if (Horizontal && torque <= 0) return;
                if (!Horizontal)
                {
                    float inside = Interior == GateInterior.Left ? -1 : 1;
                    if (torque >= 0 || fromPivot.x * inside <= 0 || direction.x * inside >= 0) return;
                }
            }

            RemainingAngle = torque < 0 ? -math.PIHALF : math.PIHALF;
            Horizontal = !Horizontal;
        }
    }
}
