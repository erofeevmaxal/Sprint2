using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Robots.Navigation
{
    public struct NavigateIntent : IComponentData, IEnableableComponent
    {
        public const float ArrivalTolerance = 0.03f;

        public Entity Target;
        public float StopDistance;
        public bool TouchTarget;
        public bool AvoidObstacles;
        public bool KeepPushing;
        public bool FixedPoint;
        public bool Reserved;
        public int PathId;
        public int Vertex;
        public float2 Anchor;
        public bool Away;
        public bool Chase;
        public float2 Point;
    }
}
