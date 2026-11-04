using Unity.Entities;

namespace Sprint2.WorldObjects.Paint
{
    public struct PaintSource : IComponentData
    {
        public float Amount;
        public float Initial;
        public float Capacity;
        public float RefillPerSecond;
        public bool RoundReset;
    }
}
