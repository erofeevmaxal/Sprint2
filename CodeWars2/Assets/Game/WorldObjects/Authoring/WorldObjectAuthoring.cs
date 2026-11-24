using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Unity.Entities;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Combat;
using UnityEngine;
using UnityEngine.Serialization;

namespace Sprint2.WorldObjects
{
    [ExecuteAlways]
    public sealed class WorldObjectAuthoring : MonoBehaviour
    {
        public WorldObjectType Type = WorldObjectType.Building;
        public BuildingKind Building;
        public bool HasDirection;
        [Min(1)] public float BaseHealth = 250;
        [Min(4)] public int StartingTerritorySide = 8;
        [FormerlySerializedAs("Owner")] public AffiliationColor Color = AffiliationColor.Neutral;
        private void Update() => ArenaPlacement.SnapInScene(transform, ArenaPlacement.Side(Type));

        private sealed class WorldObjectBaker : Baker<WorldObjectAuthoring>
        {
            public override void Bake(WorldObjectAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new WorldObject
                {
                    Type = authoring.Type,
                    Building = authoring.Building,
                    HasDirection = authoring.HasDirection
                });
                AddComponent(entity, new ColorAffiliation { Color = authoring.Color });
                if (authoring.Building == BuildingKind.Base)
                {
                    AddComponent(entity, CombatHealth.Full(authoring.BaseHealth));
                    AddComponent(entity, new StartingTerritory { Side = authoring.StartingTerritorySide });
                }
                AddComponent(entity, new ObjectReferenceId
                {
                    Value = authoring.Building == BuildingKind.Base ? 30000 + (int)authoring.Color : 0
                });
            }
        }
    }
}
