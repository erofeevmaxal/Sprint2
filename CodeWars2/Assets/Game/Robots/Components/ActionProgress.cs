using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Robots
{
    public enum ActionStatus : byte { Idle, Requested, Running, Completed }

    public struct ActionProgress : IComponentData
    {
        public ActionStatus Status;
        public float Elapsed;
        public float Travelled;
        public float3 LastPosition;
        public float LastAngle;
        public float Duration;
        public float PeakSpeed;
        public float AccelerationTime;
        public float BrakingTime;
        public bool Collided;
    }
}
