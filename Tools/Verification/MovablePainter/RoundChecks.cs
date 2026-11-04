using System;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;

public static class PainterRoundChecks
{
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        using var world = new World("Painter round reset");
        var manager = world.EntityManager;
        var match = manager.CreateEntity(typeof(MatchState), typeof(RoundResult));
        manager.AddBuffer<ScoredCell>(match);
        manager.SetComponentData(match, new MatchState { Finished = true });
        var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(0, 0) });
        var zone = manager.CreateEntity(typeof(BuildingZone), typeof(SpawnPoint), typeof(PermanentZoneColor));
        manager.SetComponentData(zone, new BuildingZone { Minimum = int2.zero, SideCells = 1 });
        manager.SetComponentData(zone, new SpawnPoint { Color = AffiliationColor.Blue });
        var source = manager.CreateEntity(typeof(PaintSource));
        manager.SetComponentData(source, new PaintSource { Amount = 7, Initial = 100, Capacity = 100 });
        var colors = world.GetOrCreateSystemManaged<PermanentZoneColorSystem>();
        colors.Update();
        Check(manager.GetComponentData<CellOwner>(cell).Value == TerritoryOwner.Blue, "Base zone did not initialize.");
        manager.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Red });
        colors.Update();
        Check(manager.GetComponentData<CellOwner>(cell).Value == TerritoryOwner.Blue, "Base zone was repainted.");
        world.GetOrCreateSystemManaged<RoundScoreSystem>().Update();
        Check(manager.GetComponentData<RoundResult>(match).BlueCells == 1, "Base zone was excluded from score.");
        Check(manager.GetComponentData<CellOwner>(cell).Value == TerritoryOwner.Neutral, "Round cleanup failed.");
        colors.Update();
        world.GetOrCreateSystemManaged<PaintRoundResetSystem>().Update();
        Check(manager.GetComponentData<CellOwner>(cell).Value == TerritoryOwner.Blue, "Base zone was not restored after cleanup.");
        Check(manager.GetComponentData<PaintSource>(source).Amount == 100, "Base paint was not reset.");
        return "PASS: permanent base color, scoring before cleanup, zone restoration and paint reset. No game was started.";
    }

    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
