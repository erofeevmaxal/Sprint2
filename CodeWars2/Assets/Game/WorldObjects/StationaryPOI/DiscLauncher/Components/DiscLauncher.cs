using Unity.Entities;

namespace Sprint2.WorldObjects.Discs
{
    public struct DiscLauncher : IComponentData
    {
        public Entity FigurePrefab;
        public float Interval;
        public float PaintCost;
        public float Impulse;
        public float MuzzleDistance;
        public float Delay;
    }
}
