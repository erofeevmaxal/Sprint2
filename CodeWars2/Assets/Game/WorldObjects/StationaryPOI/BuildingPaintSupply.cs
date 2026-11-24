using Unity.Mathematics;

namespace Sprint2.WorldObjects
{
    internal static class BuildingPaintSupply
    {
        public static float2 Forward(quaternion rotation) => math.rotate(rotation, new float3(0, -1, 0)).xy;
    }
}
