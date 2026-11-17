using Sprint2.Affiliation;
using Sprint2.WorldObjects;
using Unity.Entities;

namespace Sprint2.Arena.Spawning
{
    public struct SpawnPoint : IComponentData
    {
        public WorldObjectType Type;
        public BuildingKind Building;
        public AffiliationColor Color;
        public Entity SpawnedEntity;
        public float Probability;
        public bool Attempted;
        public int ObjectId;
    }
}
