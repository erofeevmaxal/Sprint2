using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Robots
{
    public struct RobotIdentity : IComponentData
    {
        public int ProgramSlot;

        public float2 SpawnPosition;
        public float2 ForwardDirection;

        public float CollisionRadius;
        public float MovementSpeed;
    }

    public struct RobotMotion : IComponentData
    {
        public const float NoImpact = -1;
        public const float ImpactDuration = 0.7f;

        public float2 Position;
        public float2 TargetPosition;
        public bool IsMoving;

        public float AnimationElapsedTime;
        public float ImpactElapsedTime;
    }
}
