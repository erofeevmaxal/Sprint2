using Unity.Entities;

namespace Sprint2.WorldObjects.MovablePOI
{
    public struct MovablePainter : IComponentData
    {
        public float PaintInterval;
        public float PaintCost;
        public float CommandRadius;
        public float MaximumImpulse;
        public float UntilPaint;
    }
}
