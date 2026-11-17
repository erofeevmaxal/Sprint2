using System;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;

public static class BasePaintChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        using var world = new World("Base paint connection checks");
        var manager = world.EntityManager;
        var source = manager.CreateEntity(typeof(PaintSource), typeof(ColorAffiliation), typeof(LocalTransform));
        manager.SetComponentData(source, new PaintSource { Amount = 10 });
        manager.SetComponentData(source, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(source, LocalTransform.FromPosition(new float3(2, 2, 0)));

        var spawn = manager.CreateEntity(typeof(SpawnPoint), typeof(BuildingZone));
        manager.SetComponentData(spawn, new SpawnPoint
        {
            Type = WorldObjectType.Building, Building = BuildingKind.Base,
            Color = AffiliationColor.Blue,
            SpawnedEntity = source
        });
        manager.SetComponentData(spawn, new BuildingZone { SideCells = 4 });

        var robot = manager.CreateEntity(typeof(RobotPaint), typeof(ColorAffiliation), typeof(LocalTransform));
        manager.SetComponentData(robot, new RobotPaint { Capacity = 20 });
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });

        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            var cell = new ArenaCell
            {
                Coordinate = new int2(x, y),
                OccupiedByBuilding = (x is 1 or 2) && (y is 1 or 2),
                OccupiedByWall = (x == 0 && y == 1) || (x == 1 && y == 0)
            };
            AddCell(cell);
        }

        using var query = manager.CreateEntityQuery(typeof(ArenaCell));
        using var zoneCells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
        foreach (var cell in zoneCells)
        {
            MoveRobot(cell.Coordinate);
            Check(RobotPaintTransfer.FindSource(manager, robot) == (cell.Blocked ? Entity.Null : source),
                $"Unexpected source for base cell {cell.Coordinate}.");
        }

        MoveRobot(new int2(0, 0));
        Check(RobotPaintTransfer.Take(manager, robot, 2), "Could not take paint on the isolated corner of the base zone.");
        Check(manager.GetComponentData<RobotPaint>(robot).Amount == 2 && manager.GetComponentData<PaintSource>(source).Amount == 8,
            "Paint transfer did not update both reserves.");
        Check(RobotPaintTransfer.TryNearestConnectedPoint(manager, robot, out var point) && point.Equals(new float2(0.5f, 0.5f)),
            "The isolated corner is missing from the connected cells.");

        AddCell(new ArenaCell { Coordinate = new int2(4, 3) });
        AddCell(new ArenaCell { Coordinate = new int2(6, 3) });
        MoveRobot(new int2(4, 3));
        Check(RobotPaintTransfer.FindSource(manager, robot) == source, "An adjacent own-color cell lost its connection.");
        MoveRobot(new int2(6, 3));
        Check(!RobotPaintTransfer.Take(manager, robot), "An isolated cell outside the base zone could take paint.");

        var diagonal = new int2(5, 4);
        AddCell(new ArenaCell { Coordinate = diagonal });
        MoveRobot(diagonal);
        Check(RobotPaintTransfer.FindSource(manager, robot) == source, "The diagonal trail did not connect to the source.");
        Check(RobotPaintTransfer.TryNearestConnectedPoint(manager, robot, out point) && point.Equals(CellCoordinates.Center(diagonal)),
            "The nearest-cell search missed the diagonal trail.");

        return "PASS: free base cells and edge-connected and diagonal trails can take paint. Isolated cells cannot.";

        void AddCell(ArenaCell cell)
        {
            var entity = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(entity, cell);
            manager.SetComponentData(entity, new CellOwner { Value = cell.Blocked ? TerritoryOwner.Neutral : TerritoryOwner.Blue });
        }

        void MoveRobot(int2 coordinate) => manager.SetComponentData(robot,
            LocalTransform.FromPosition(new float3(CellCoordinates.Center(coordinate), 0)));
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
