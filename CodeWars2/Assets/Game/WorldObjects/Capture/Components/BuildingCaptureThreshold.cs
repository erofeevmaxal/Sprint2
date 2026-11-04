using Unity.Entities;

namespace Sprint2.WorldObjects.Capture
{
    public struct BuildingCaptureThreshold : IComponentData
    {
        public int RequiredPercent;
    }
}
