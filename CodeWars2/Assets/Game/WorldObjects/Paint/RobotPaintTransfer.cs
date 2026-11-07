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
        public static bool Take(EntityManager manager, Entity robot, float requested = float.PositiveInfinity)
        {
            if (requested <= 0 || !manager.HasComponent<RobotPaint>(robot)) return false;
            var paint = manager.GetComponentData<RobotPaint>(robot);
            if (paint.Amount >= paint.Capacity) return false;

            var entity = FindSource(manager, robot, float.Epsilon);
            if (entity == Entity.Null) return false;

            var source = manager.GetComponentData<PaintSource>(entity);
            float amount = math.min(requested, math.min(paint.Capacity - paint.Amount, source.Amount));
            source.Amount -= amount;
            paint.Amount += amount;
            manager.SetComponentData(entity, source);
            manager.SetComponentData(robot, paint);
            return true;
        }

        public static Entity FindSource(EntityManager manager, Entity robot, float minimumPaint = 0)
        {
            var color = manager.GetComponentData<ColorAffiliation>(robot).Color;
            if (color == AffiliationColor.Neutral) return Entity.Null;

            var target = CellCoordinates.FromPosition(manager.GetComponentData<LocalTransform>(robot).Position.xy);
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var cells = new PaintTerritory(manager).Colors;
            return cells.TryGetValue(target, out var owner) && owner == territory
                ? PaintConnection.FindAvailableSource(manager, target, color, cells, minimumPaint) : Entity.Null;
        }

        public static bool TryNearestConnectedPoint(EntityManager manager, Entity robot, out float2 result)
        {
            result = default;
            var color = manager.GetComponentData<ColorAffiliation>(robot).Color;
            if (color == AffiliationColor.Neutral) return false;

            var position = manager.GetComponentData<LocalTransform>(robot).Position.xy;
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var cells = new PaintTerritory(manager).Colors;
            float best = float.PositiveInfinity;
            foreach (var cell in PaintConnection.ConnectedCells(manager, color, territory, cells))
            {
                var point = CellCoordinates.Center(cell);
                float distance = math.distancesq(position, point);
                if (distance > best || (distance == best &&
                    (point.y > result.y || (point.y == result.y && point.x >= result.x)))) continue;
                best = distance;
                result = point;
            }
            return !float.IsPositiveInfinity(best);
        }
    }
}
