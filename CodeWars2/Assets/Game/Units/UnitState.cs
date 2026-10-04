using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

namespace Sprint2.Units
{
    public struct UnitState : IComponentData
    {
        [GhostField] public int Owner;
        [GhostField] public int Index;
        [GhostField] public bool Attached;
    }

    public struct SpawnPoint : IComponentData
    {
        public Entity Prefab;
        public int Slot;
        public int Index;
        public float3 Position;
        public quaternion Rotation;
    }

    public struct SpawnedUnit : IComponentData
    {
        public Entity Value;
    }
}
