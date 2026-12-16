using System.Collections.Generic;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    internal sealed class DeploymentClearance
    {
        internal const float DefaultRadius = 1.1f;
        private readonly Dictionary<int2, (TerritoryOwner Owner, bool Blocked)> cells = new();
        private readonly List<(float2 Center, float Radius)> robots = new();
        private readonly List<(Aabb Bounds, RigidBody Body)> obstacles = new();
        private readonly List<ArenaWallTriangle> perimeter = new();

        internal void Clear()
        {
            cells.Clear();
            robots.Clear();
            obstacles.Clear();
            perimeter.Clear();
        }

        internal void AddEdge(ArenaWallTriangle triangle) => perimeter.Add(triangle);

        internal void AddRobot(float2 center, float radius) => robots.Add((center, radius));

        internal void AddCell(ArenaCell cell, TerritoryOwner owner) =>
            cells.Add(cell.Coordinate, (owner, cell.Blocked));

        internal TerritoryOwner OwnerAt(int2 coordinate) =>
            cells.TryGetValue(coordinate, out var cell) && !cell.Blocked ? cell.Owner : TerritoryOwner.Neutral;

        internal PlacementCellStatus CheckPaint(int2 coordinate, TerritoryOwner owner)
        {
            if (!cells.TryGetValue(coordinate, out var cell)) return PlacementCellStatus.Outside;
            if (cell.Blocked) return PlacementCellStatus.Blocked;
            return owner != TerritoryOwner.Neutral && cell.Owner == owner
                ? PlacementCellStatus.Open : PlacementCellStatus.WrongOwner;
        }

        internal static int PaintExtent(float radius) => (int)math.ceil(radius - 0.5f);

        internal static bool RequiresPaint(int2 offset, float radius)
        {
            var nearest = math.max(math.abs((float2)offset) - 0.5f, 0);
            return math.lengthsq(nearest) < radius * radius;
        }

        internal PlacementCellStatus CheckPlacement(TerritoryOwner owner, int2 coordinate, float radius,
            bool requirePaintAround = true)
        {
            var status = CheckPaint(coordinate, owner);
            if (status != PlacementCellStatus.Open) return status;

            status = Check(CellCoordinates.Center(coordinate), radius);
            if (status != PlacementCellStatus.Open) return status;

            int extent = PaintExtent(radius);
            for (int y = -extent; y <= extent; y++)
            for (int x = -extent; x <= extent; x++)
            {
                var offset = new int2(x, y);
                if (!RequiresPaint(offset, radius)) continue;
                var surrounding = CheckPaint(coordinate + offset, owner);
                if (surrounding is PlacementCellStatus.Outside or PlacementCellStatus.Blocked) return surrounding;
                if (requirePaintAround && surrounding == PlacementCellStatus.WrongOwner) return surrounding;
            }
            return PlacementCellStatus.Open;
        }

        internal void AddObstacle(LocalTransform pose, PhysicsCollider collider)
        {
            var body = new RigidBody
            {
                Collider = collider.Value,
                WorldFromBody = new RigidTransform(pose.Rotation, pose.Position),
                Scale = pose.Scale
            };
            var bounds = body.CalculateAabb();
            obstacles.Add((bounds, body));
        }

        internal PlacementCellStatus Check(float2 center, float radius = DefaultRadius)
        {
            // The border cuts through partially painted cells, especially in the rounded corners.
            foreach (var triangle in perimeter)
                if (ArenaFieldGeometry.OverlapsCircle(triangle, center, radius)) return PlacementCellStatus.Outside;

            var input = new PointDistanceInput
            {
                Position = new float3(center, 0), MaxDistance = radius, Filter = CollisionFilter.Default
            };
            foreach (var obstacle in obstacles)
            {
                var bounds = obstacle.Bounds;
                bounds.Expand(radius);
                if (bounds.Contains(input.Position) && obstacle.Body.CalculateDistance(input))
                    return PlacementCellStatus.Blocked;
            }

            foreach (var robot in robots)
                if (math.distancesq(robot.Center, center) < (radius + robot.Radius) * (radius + robot.Radius))
                    return PlacementCellStatus.Occupied;

            return PlacementCellStatus.Open;
        }
    }
}
