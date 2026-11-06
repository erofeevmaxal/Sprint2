using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Robots;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    public static class RobotPaintTransfer
    {
        public static bool Take(EntityManager manager, Entity robot)
        {
            if (!manager.HasComponent<RobotPaint>(robot)) return false;
            var paint = manager.GetComponentData<RobotPaint>(robot);
            var color = manager.GetComponentData<ColorAffiliation>(robot).Color;
            if (paint.Amount >= paint.Capacity || color == AffiliationColor.Neutral) return false;

            var target = CellCoordinates.FromPosition(manager.GetComponentData<LocalTransform>(robot).Position.xy);
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var cells = new PaintTerritory(manager).Colors;
            if (!cells.TryGetValue(target, out var owner) || owner != territory) return false;

            var entity = PaintConnection.FindAvailableSource(manager, target, color, cells, float.Epsilon);
            if (entity == Entity.Null) return false;

            var source = manager.GetComponentData<PaintSource>(entity);
            float amount = math.min(paint.Capacity - paint.Amount, source.Amount);
            source.Amount -= amount;
            paint.Amount += amount;
            manager.SetComponentData(entity, source);
            manager.SetComponentData(robot, paint);
            return true;
        }
    }
}
