using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Arena.Cells
{
    public struct StartingTerritory : IComponentData
    {
        public int Side;
        public bool Seeded;
    }

    [DisableAutoCreation]
    public partial class StartingTerritorySystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<ArenaCell>();

        protected override void OnUpdate()
        {
            foreach (var (territory, team, pose) in SystemAPI.Query<RefRW<StartingTerritory>,
                         RefRO<ColorAffiliation>, RefRO<LocalTransform>>())
            {
                if (territory.ValueRO.Seeded || team.ValueRO.Color == AffiliationColor.Neutral) continue;
                var color = team.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                int side = territory.ValueRO.Side;
                var min = CellCoordinates.FromPosition(pose.ValueRO.Position.xy) - side / 2;
                foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
                {
                    int2 offset = cell.ValueRO.Coordinate - min;
                    if (!cell.ValueRO.Blocked && math.all(offset >= 0) && math.all(offset < side))
                        owner.ValueRW.Value = color;
                }
                territory.ValueRW.Seeded = true;
            }
        }
    }
}
