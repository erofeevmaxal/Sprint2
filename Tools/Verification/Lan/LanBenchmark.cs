using System;
using System.IO;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public static class LanBenchmark
{
    private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Type Net(string name) => typeof(MatchState).Assembly.GetType("Sprint2.Multiplayer." + name, true);

    public static string Run()
    {
        return (string)typeof(LanBenchmark).GetMethod(nameof(Measure), BindingFlags.Static | BindingFlags.NonPublic)
            .MakeGenericMethod(Net("LanPacket"), Net("Message")).Invoke(null, null);
    }

    private static object Setup(World world, out Entity match, out Entity[] cells, out Entity[] shots)
    {
        var em = world.EntityManager;
        world.GetOrCreateSystemManaged<Sprint2.Composition.RobotSimulationGroup>();
        world.GetOrCreateSystemManaged<Sprint2.Programming.Execution.ProgramExecutorSystem>();
        match = em.CreateEntity(typeof(MatchState), typeof(RoundClock), typeof(ArenaEvents), typeof(RoundResult));
        var projectile = em.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
        var prefab = em.CreateEntity(typeof(Prefab), typeof(RobotWeapon));
        em.SetComponentData(prefab, new RobotWeapon { BulletPrefab = projectile });
        em.AddBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = prefab });
        var players = em.AddBuffer<PlayerDeployment>(match);
        players.Add(default);
        players.Add(default);
        cells = new Entity[1364];
        for (int i = 0; i < cells.Length; i++)
        {
            var e = cells[i] = em.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            em.SetComponentData(e, new ArenaCell { Coordinate = new int2(i % 44, i / 44) });
            em.SetComponentData(e, new CellOwner { Value = (TerritoryOwner)(i * 13 % 17 % 3) });
        }
        for (int i = 1; i <= 24; i++)
        {
            var e = em.CreateEntity(typeof(ObjectReferenceId), typeof(LocalTransform));
            em.SetComponentData(e, new ObjectReferenceId { Value = i });
            em.SetComponentData(e, LocalTransform.FromPosition(new float3(i, i * .3f, 0)));
        }
        shots = new Entity[32];
        for (int i = 0; i < shots.Length; i++) shots[i] = em.Instantiate(projectile);

        return Activator.CreateInstance(Net("ArenaReplica"), Methods, null, new object[] { world, match }, null);
    }

    private static string Measure<T, TKind>() where T : unmanaged, IComponentData
    {
        using var host = new World("Host", WorldFlags.Editor);
        using var guest = new World("Guest", WorldFlags.Editor);
        using var wire = new World("RPC", WorldFlags.Editor);
        var source = Setup(host, out var match, out var cells, out var shots);
        var target = Setup(guest, out _, out var remoteCells, out _);
        var write = (Action<BinaryWriter>)source.GetType().GetMethod("Write", Methods).CreateDelegate(typeof(Action<BinaryWriter>), source);
        var read = (Action<BinaryReader>)target.GetType().GetMethod("Read", Methods).CreateDelegate(typeof(Action<BinaryReader>), target);
        var network = Net("LanSession").GetProperty("Network", BindingFlags.Static | BindingFlags.NonPublic);
        var type = Net("LanPackets");
        var send = type.GetMethod("Send", Methods);
        var receive = type.GetMethod("Receive", Methods);
        var sender = Activator.CreateInstance(type);
        var receiver = Activator.CreateInstance(type);
        var field = typeof(T).GetField("Data");
        var kind = Enum.Parse(typeof(TKind), "State");
        int calls = 0;
        Action<TKind, BinaryReader> consume = (_, r) => { read(r); calls++; };
        using var query = wire.EntityManager.CreateEntityQuery(typeof(T));
        const int frames = 120;
        long bytes = 0, parts = 0;
        var elapsed = new System.Diagnostics.Stopwatch();
        network.SetValue(null, wire);
        try
        {
            for (int n = -10; n < frames; n++)
            {
                // Force different chunk layouts after both replicas have indexed the board.
                if (n == -8) guest.EntityManager.AddComponent<ColorAffiliation>(remoteCells[0]);
                double time = (n + 10) / 30.0;
                host.SetTime(new Unity.Core.TimeData(time, .033f));
                guest.SetTime(host.Time);
                host.EntityManager.SetComponentData(match, new RoundClock { Elapsed = time });
                int index = (n + 10) * 47 % cells.Length;
                host.EntityManager.SetComponentData(cells[index], new CellOwner { Value = TerritoryOwner.Blue });
                for (int i = 0; i < shots.Length; i++)
                    host.EntityManager.SetComponentData(shots[i], LocalTransform.FromPosition(
                        new float3(math.sin(i + n * .01f) * 12, i - n * .042f, -.3f)));

                if (n == 0) elapsed.Reset();
                elapsed.Start();
                send.Invoke(sender, new object[] { Entity.Null, kind, write });
                using var packets = query.ToComponentDataArray<T>(Allocator.Temp);
                foreach (var packet in packets) receive.Invoke(receiver, new object[] { packet, consume });
                wire.EntityManager.DestroyEntity(query);
                elapsed.Stop();

                if (n < 0) continue;
                if (guest.EntityManager.GetComponentData<CellOwner>(remoteCells[index]).Value != TerritoryOwner.Blue)
                    throw new Exception("Stale cell");
                parts += packets.Length;
                foreach (var packet in packets) bytes += ((FixedString512Bytes)field.GetValue(packet)).Length;
            }
            if (calls != frames + 10) throw new Exception("Missing state");
            for (int i = 0; i < cells.Length; i++)
                if (guest.EntityManager.GetComponentData<CellOwner>(remoteCells[i]).Value !=
                    host.EntityManager.GetComponentData<CellOwner>(cells[i]).Value)
                    throw new Exception("Mismatched ownership at " + i);
            return $"Per frame: {bytes / frames} payload bytes, {parts / (double)frames:F2} RPCs, " +
                $"{elapsed.Elapsed.TotalMilliseconds / frames:F3} ms (includes reflection)";
        }
        finally { network.SetValue(null, null); }
    }
}
