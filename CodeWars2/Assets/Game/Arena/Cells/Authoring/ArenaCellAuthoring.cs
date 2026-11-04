using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Arena.Cells
{
    public sealed class ArenaCellAuthoring : MonoBehaviour
    {
        public Vector2Int Coordinate;
        public TerritoryOwner InitialOwner;

        private sealed class CellBaker : Baker<ArenaCellAuthoring>
        {
            public override void Bake(ArenaCellAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new ArenaCell
                {
                    Coordinate = new int2(authoring.Coordinate.x, authoring.Coordinate.y)
                });
                AddComponent(entity, new CellOwner { Value = authoring.InitialOwner });
            }
        }
    }
}
