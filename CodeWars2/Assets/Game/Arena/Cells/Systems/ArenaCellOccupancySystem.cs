using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Arena.Cells
{
    [DisableAutoCreation]
    public partial class ArenaCellOccupancySystem : SystemBase
    {
        private EntityQuery walls;
        private EntityQuery objects;
        private EntityQuery cells;
        private (int Walls, int Objects, int Cells) previousOrder;
        private bool initialized;

        protected override void OnCreate()
        {
            walls = GetEntityQuery(typeof(ArenaWallTriangle));
            objects = GetEntityQuery(typeof(WorldObject));
            cells = GetEntityQuery(typeof(ArenaCell));
            RequireForUpdate(cells);
        }

        protected override void OnUpdate()
        {
            var order = (walls.GetCombinedComponentOrderVersion(false), objects.GetCombinedComponentOrderVersion(false),
                cells.GetCombinedComponentOrderVersion(false));
            if (initialized && order == previousOrder) return;
            initialized = true;
            previousOrder = order;

            using var wallTriangles = new NativeParallelMultiHashMap<int2, ArenaWallTriangle>(128, Allocator.Temp);
            foreach (var triangles in SystemAPI.Query<DynamicBuffer<ArenaWallTriangle>>().WithNone<Wall, PivotGate>())
            foreach (var triangle in triangles)
            {
                var minimum = CellCoordinates.FromPosition(math.min(triangle.A, math.min(triangle.B, triangle.C)));
                var maximum = CellCoordinates.FromPosition(math.max(triangle.A, math.max(triangle.B, triangle.C)));
                for (int y = minimum.y; y <= maximum.y; y++)
                for (int x = minimum.x; x <= maximum.x; x++)
                {
                    var coordinate = new int2(x, y);
                    if (ArenaFieldGeometry.OverlapsCell(triangle, coordinate)) wallTriangles.Add(coordinate, triangle);
                }
            }

            using var buildingCells = new NativeHashSet<int2>(32, Allocator.Temp);
            foreach (var (item, pose) in SystemAPI.Query<RefRO<WorldObject>, RefRO<LocalTransform>>())
            {
                if (!ArenaPlacement.IsBuilding(item.ValueRO.Type)) continue;
                var minimum = (int2)CellCoordinates.Snap(pose.ValueRO.Position.xy, CellCoordinates.BuildingSide)
                    - CellCoordinates.BuildingSide / 2;
                for (int y = 0; y < CellCoordinates.BuildingSide; y++)
                for (int x = 0; x < CellCoordinates.BuildingSide; x++)
                    buildingCells.Add(minimum + new int2(x, y));
            }

            var coverage = new WallCellCoverage();
            foreach (var (cell, owner) in SystemAPI.Query<RefRW<ArenaCell>, RefRW<CellOwner>>())
            {
                var coordinate = cell.ValueRO.Coordinate;
                bool occupied = buildingCells.Contains(coordinate);
                bool buildingChanged = cell.ValueRO.OccupiedByBuilding != occupied;
                cell.ValueRW.OccupiedByWall = coverage.IsCovered(coordinate, wallTriangles);
                cell.ValueRW.OccupiedByBuilding = occupied;
                if (cell.ValueRO.OccupiedByWall || buildingChanged) owner.ValueRW.Value = TerritoryOwner.Neutral;
            }
        }
    }
}
