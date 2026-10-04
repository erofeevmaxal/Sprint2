using Unity.Mathematics;

namespace Sprint2.Programming.Commands
{
    public static class MoveForwardCommand
    {
        public static float3 Target(float3 position, quaternion rotation, float step)
        {
            float3 direction = math.round(math.mul(rotation, new float3(0, 0, 1)));
            return position + direction * step;
        }
    }
}
