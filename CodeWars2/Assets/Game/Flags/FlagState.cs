using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

namespace Sprint2.Flags
{
    public struct FlagState : IComponentData
    {
        [GhostField] public int Team;
        [GhostField] public float3 Home;
        [GhostField] public Entity Carrier;
        public Entity DroppedBy;
    }
}
