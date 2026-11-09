using Unity.Entities;

namespace Sprint2.WorldObjects
{
    public struct WorldObject : IComponentData
    {
        public WorldObjectType Type;
        public BuildingKind Building;
        public bool HasDirection;
    }
}
