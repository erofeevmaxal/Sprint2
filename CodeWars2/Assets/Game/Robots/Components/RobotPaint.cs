using Unity.Entities;

namespace Sprint2.Robots
{
    public struct RobotPaint : IComponentData
    {
        public float Amount;
        public float Capacity;
        public float BaseCapacity;
        public float RefillPerSecond;
    }
}
