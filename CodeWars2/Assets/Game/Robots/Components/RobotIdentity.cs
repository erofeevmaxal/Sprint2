using Unity.Entities;

namespace Sprint2.Robots
{
    public struct RobotIdentity : IComponentData
    {
        public int Player;
        public int Slot;
    }
}
