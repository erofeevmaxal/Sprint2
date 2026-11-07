using Unity.Entities;

namespace Sprint2.Equipment
{
    public struct ModulePickup : IComponentData
    {
        public ModuleKind Kind;
        public float Radius;
        public bool Collected;
        public double CollectedAt;
        public int SavedReference;
    }
}
