using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Unity.Entities;
using Sprint2.WorldObjects.Selection;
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
                AddComponent<ObjectReferenceId>(entity);

            }
        }
    }
}
