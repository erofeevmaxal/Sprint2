using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Transforms;

namespace Sprint2.Equipment
{
    [DisableAutoCreation]
    public partial class RobotPainterSystem : SystemBase
    {
        private const float PaintInterval = 0.1f;
        private const float PaintCost = 1;

        protected override void OnUpdate()
        {
            PaintTerritory field = null;
            foreach (var (equipment, paint, pose, affiliation) in
                     SystemAPI.Query<RefRW<RobotEquipment>, RefRW<RobotPaint>, RefRO<LocalTransform>, RefRO<ColorAffiliation>>())
            {
                if (equipment.ValueRO.Kind != ModuleKind.Painter || paint.ValueRO.Amount < PaintCost) continue;
                var color = affiliation.ValueRO.Color;
                if (color == AffiliationColor.Neutral) continue;

                equipment.ValueRW.UntilPaint -= SystemAPI.Time.DeltaTime;
                if (equipment.ValueRO.UntilPaint > 0) continue;
                equipment.ValueRW.UntilPaint += PaintInterval;

                field ??= new PaintTerritory(EntityManager);
                var coordinate = CellCoordinates.FromPosition(pose.ValueRO.Position.xy);
                var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                if (!field.CanPaint(coordinate, territory)) continue;

                field.Apply(coordinate, territory);
                paint.ValueRW.Amount -= PaintCost;
            }
        }
    }
}
