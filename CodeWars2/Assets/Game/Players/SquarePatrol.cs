using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

namespace Sprint2.Players
{
    public struct SquarePatrol : IComponentData
    {
        [GhostField] public int Slot;
        public float3 Origin;
        public float Side;
        public float Speed;
        public float Distance;
    }

    public static class SquareRoute
    {
        public static float3 Position(float3 origin, float side, float distance)
        {
            float edge = math.frac(distance / (4f * side)) * 4f;
            if (edge < 1f) return origin + new float3(edge * side, 0, 0);
            if (edge < 2f) return origin + new float3(side, 0, (edge - 1f) * side);
            if (edge < 3f) return origin + new float3((3f - edge) * side, 0, side);
            return origin + new float3(0, 0, (4f - edge) * side);
        }
    }
}
