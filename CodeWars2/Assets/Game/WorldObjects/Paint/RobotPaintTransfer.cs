using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Robots;
using Sprint2.Equipment;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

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

            var position = manager.GetComponentData<LocalTransform>(robot).Position.xy;
            var target = CellCoordinates.FromPosition(position);
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var cells = new PaintTerritory(manager).Colors;
            if (cells.TryGetValue(target, out var owner) && owner == territory)
            {
                var source = PaintConnection.FindAvailableSource(manager, target, color, cells, minimumPaint);
                if (source != Entity.Null) return source;
            }

            float radius = UpgradeEffects.Read(manager, robot).PaintRadius;
            if (radius <= 0) return Entity.Null;
            var connected = PaintConnection.ConnectedCells(manager, color, territory, cells, minimumPaint);
            float best = radius * radius;
            bool found = false;
            var nearest = default(int2);
            foreach (var cell in connected)
            {
                float distance = math.distancesq(position, CellCoordinates.Center(cell));
                if (distance > best) continue;
                best = distance;
                nearest = cell;
                found = true;
            }
            return found ? PaintConnection.FindAvailableSource(manager, nearest, color, cells, minimumPaint) : Entity.Null;
        }

        public static bool TryNearestConnectedPoint(EntityManager manager, Entity robot, out float2 result,
            bool requireReachable = false)
        {
            result = default;
            var color = manager.GetComponentData<ColorAffiliation>(robot).Color;
            if (color == AffiliationColor.Neutral) return false;

            var position = manager.GetComponentData<LocalTransform>(robot).Position.xy;
            float radius = UpgradeEffects.Read(manager, robot).PaintRadius;
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var cells = new PaintTerritory(manager).Colors;
            var connected = new List<int2>(PaintConnection.ConnectedCells(manager, color, territory, cells));
            connected.Sort((left, right) =>
            {
                int distance = math.distancesq(position, CellCoordinates.Center(left))
                    .CompareTo(math.distancesq(position, CellCoordinates.Center(right)));
                if (distance != 0) return distance;
                int row = left.y.CompareTo(right.y);
                return row != 0 ? row : left.x.CompareTo(right.x);
            });

            var path = requireReachable ? new List<Vector3>() : null;
            var start = new Vector3(position.x, position.y, 0);
            foreach (var cell in connected)
            {
                var point = CellCoordinates.Center(cell);
                if (radius > 0)
                {
                    var offset = position - point;
                    point += math.normalizesafe(offset) * math.min(math.length(offset), math.max(0, radius - 0.05f));
                }
                if (requireReachable)
                {
                    bool reachable;
                    if (radius > 0)
                    {
                        reachable = SmoothNavigationPath.Build(start, new Vector3(point.x, point.y, 0),
                            CellNavigationTarget.StopDistance, path);
                        if (!reachable && CellNavigationTarget.TryGetPoint(cell, out point))
                            reachable = SmoothNavigationPath.Build(start, new Vector3(point.x, point.y, 0),
                                CellNavigationTarget.StopDistance, path);
                    }
                    else
                        reachable = CellNavigationTarget.TryGetPoint(cell, out point) &&
                            SmoothNavigationPath.Build(start, new Vector3(point.x, point.y, 0),
                                CellNavigationTarget.StopDistance, path);

                    if (!reachable) continue;
                }

                result = point;
                return true;
            }

            return false;
        }
    }
}
