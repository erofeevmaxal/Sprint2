using Unity.Mathematics;

namespace Sprint2.Arena.Spawning
{
    public static class SpawnOrientation
    {
        public static quaternion FaceCenter(float3 position)
        {
            // The front of the top-down artwork points along local -Y.
            float angle = position.x < 0 ? math.PI / 2
                : position.x > 0 ? -math.PI / 2
                : math.PI;
            return quaternion.RotateZ(angle);
        }
    }
}
