using Sprint2.WorldObjects;
using Unity.Entities;

namespace Sprint2.Arena.Spawning
{
    public struct SpawnPoolEntry : IBufferElementData
    {
        public WorldObjectType Type;
        public BuildingKind Building;
        public Entity Prefab;
    }
}
