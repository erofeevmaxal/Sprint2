using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Mortar
{
    public struct MortarShell : IComponentData
    {
        public float2 Start;
        public float2 Target;
        public float Duration;
        public float Age;
        public float Radius;
        public float ArcHeight;
    }
}
