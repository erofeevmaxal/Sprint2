using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.WorldObjects.MovablePOI
{
    [DisableAutoCreation]
    public partial class MovablePaintSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            PaintTerritory field = null;

            foreach (var (painterRef, pose, affiliation) in
                     SystemAPI.Query<RefRW<MovablePainter>, RefRO<LocalTransform>, RefRW<ColorAffiliation>>())
            {
                var coordinate = CellCoordinates.FromPosition(pose.ValueRO.Position.xy);
                field ??= new PaintTerritory(EntityManager);
                if (!field.Colors.TryGetValue(coordinate, out var cellColor)) continue;
                if (cellColor != TerritoryOwner.Neutral)
                    affiliation.ValueRW.Color = cellColor == TerritoryOwner.Blue ? AffiliationColor.Blue : AffiliationColor.Red;

                painterRef.ValueRW.UntilPaint -= SystemAPI.Time.DeltaTime;
                if (painterRef.ValueRO.UntilPaint > 0) continue;
                painterRef.ValueRW.UntilPaint = painterRef.ValueRO.PaintInterval;

                var color = affiliation.ValueRO.Color;
                if (color == AffiliationColor.Neutral) continue;
                var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                if (!field.CanPaint(coordinate, territory)) continue;
                var selected = PaintConnection.FindAvailableSource(EntityManager, coordinate, color,
                    field.Colors, painterRef.ValueRO.PaintCost);
                if (selected == Entity.Null) continue;

                var supply = EntityManager.GetComponentData<PaintSource>(selected);
                supply.Amount -= painterRef.ValueRO.PaintCost;
                EntityManager.SetComponentData(selected, supply);
                field.Apply(coordinate, territory);
            }
        }
    }
}
