using Unity.Entities;

namespace Sprint2.WorldObjects.LaserCannon
{
    public struct LaserLauncher : IComponentData
    {
        public Entity BeamPrefab;
        public float Range;
        public float Interval;
        public float PaintCost;
        public float MuzzleDistance;
        public float Delay;
    }
}
