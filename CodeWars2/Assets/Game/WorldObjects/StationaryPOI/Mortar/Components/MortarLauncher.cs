using Unity.Entities;

namespace Sprint2.WorldObjects.Mortar
{
    public struct MortarLauncher : IComponentData
    {
        public Entity ShellPrefab;
        public float Interval;
        public float PaintCost;
        public float MinimumRange;
        public float MaximumRange;
        public float FlightTime;
        public float Radius;
        public float ArcHeight;
        public float Delay;
    }
}
