using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.MovablePOI
{
    [DisableAutoCreation]
    public partial class MovableOwnershipSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            var cells = new Dictionary<int2, TerritoryOwner>();
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
                cells[cell.ValueRO.Coordinate] = owner.ValueRO.Value;

            foreach (var (pose, affiliation) in SystemAPI.Query<RefRO<LocalTransform>, RefRW<ColorAffiliation>>().WithAll<MovablePainter>())
                if (cells.TryGetValue(CellCoordinates.FromPosition(pose.ValueRO.Position.xy), out var color)
                    && color != TerritoryOwner.Neutral)
                    affiliation.ValueRW.Color = color == TerritoryOwner.Blue ? AffiliationColor.Blue : AffiliationColor.Red;
        }
    }
}
