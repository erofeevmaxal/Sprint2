using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    // One visual event per impact, retained until the next reliable snapshot.
    internal struct PaintBurst : IBufferElementData
    {
        public double Time;
        public float2 Origin;
        public uint Seed;
        public AffiliationColor Color;
    }
}
