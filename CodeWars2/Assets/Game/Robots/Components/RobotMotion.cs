using Unity.Entities;

namespace Sprint2.Robots
{
    public struct RobotMotion : IComponentData
    {
        public float Speed;
        public float AccelerationTime;
        public float BrakingTime;
        public float TurnSpeed;
    }
}
