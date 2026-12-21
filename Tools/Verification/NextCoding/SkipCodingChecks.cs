using System;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Presentation.Simulation;
using Unity.Entities;

public static class SkipCodingChecks
{
    public static string Run()
    {
        using var world = new World("Skip Coding Time", WorldFlags.Editor);
        var manager = world.EntityManager;
        var match = manager.CreateEntity(typeof(MatchState), typeof(RoundClock), typeof(CodingWindow));
        manager.SetComponentData(match, new MatchState { Running = true });
        var windows = manager.GetBuffer<CodingWindow>(match);
        windows.Add(new CodingWindow { At = 5, Seconds = 30, CountStep = 1 });
        windows.Add(new CodingWindow { At = 420, Seconds = 30, CountStep = 1 });
        var skip = typeof(SimulationDebugConsole).GetMethod("SkipCoding", BindingFlags.Static | BindingFlags.NonPublic);

        foreach (double age in new[] { 10d, 31d })
        {
            var clock = new RoundClock { Elapsed = 5, Duration = 600, Remaining = 595 };
            clock.Coding.Tick(5, (float)age, windows);
            manager.SetComponentData(match, clock);
            skip.Invoke(null, new object[] { manager });
            skip.Invoke(null, new object[] { manager });

            clock = manager.GetComponentData<RoundClock>(match);
            if (clock.Coding.Active || clock.Coding.Next != 1 || clock.Coding.Paused != age ||
                clock.Elapsed != 5 || clock.Remaining != 595 || clock.Coding.Tick(419, 0, windows) ||
                !clock.Coding.Tick(420, 0, windows))
                throw new InvalidOperationException("Skip changed the round timeline.");
        }

        return "PASS: skip during coding and countdown, repeated skip, next window";
    }
}
