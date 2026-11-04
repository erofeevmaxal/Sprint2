using Unity.Entities;

namespace Sprint2.Robots.Navigation
{
    public struct NavigateIntent : IComponentData, IEnableableComponent
    {
        public Entity Target;
        public float StopDistance;
        public bool AvoidObstacles;
    }
}
