using Sprint2.Robots.Shooting;
using Unity.Entities;

namespace Sprint2.Robots
{
    public struct RobotPaint : IComponentData
    {
        public float Amount;
        public float Capacity;
        public float BaseCapacity;
        public float RefillPerSecond;

        // Old commands can also run on standalone weapons with no RobotAttack component.
        internal static bool TryRead(EntityManager manager, Entity robot, out RobotPaint paint)
        {
            if (manager.HasComponent<RobotAttack>(robot))
            {
                var attack = manager.GetComponentData<RobotAttack>(robot);
                paint = new RobotPaint { Amount = attack.Paint, Capacity = attack.MaxPaint };
                return true;
            }
            paint = default;
            if (!manager.HasComponent<RobotPaint>(robot)) return false;
            paint = manager.GetComponentData<RobotPaint>(robot);
            return true;
        }

        internal void Store(EntityManager manager, Entity robot)
        {
            if (!manager.HasComponent<RobotAttack>(robot))
            {
                manager.SetComponentData(robot, this);
                return;
            }
            var attack = manager.GetComponentData<RobotAttack>(robot);
            attack.Paint = Amount;
            attack.MaxPaint = Capacity;
            manager.SetComponentData(robot, attack);
        }
    }
}
