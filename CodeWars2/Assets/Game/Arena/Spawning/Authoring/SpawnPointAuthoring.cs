using Sprint2.Affiliation;
using Sprint2.WorldObjects;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Serialization;

namespace Sprint2.Arena.Spawning
{
    public sealed class SpawnPointAuthoring : MonoBehaviour
    {
        public WorldObjectType Type = WorldObjectType.StationaryPoi;
        [FormerlySerializedAs("Owner")] public AffiliationColor Color = AffiliationColor.Neutral;

        private sealed class SpawnPointBaker : Baker<SpawnPointAuthoring>
        {
            public override void Bake(SpawnPointAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new SpawnPoint
                {
                    Type = authoring.Type,
                    Color = authoring.Color
                });
            }
        }
    }
}
