using Unity.Entities;

namespace Sprint2.Equipment
{
    public struct CollectedUpgrade : IBufferElementData
    {
        public ModuleKind Kind;
    }
}
