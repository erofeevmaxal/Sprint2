using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.Robots
{
    public struct RobotHome : IComponentData
    {
        public LocalTransform Pose;
    }
}
