using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Programming.Rules;
using Unity.Entities;
using UnityEngine;
using UnityEditor.SceneManagement;
using Sprint2.WorldObjects.Walls;
using Sprint2.Arena;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using Unity.NetCode;
using Sprint2.Affiliation;
using Sprint2.WorldObjects.Paint;

public static class LanChecks
{
    public static string Run()
    {
        var assembly = typeof(MatchState).Assembly;
        var stream = assembly.GetType("Sprint2.Multiplayer.ComponentStream", true);
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        var buffer = new MemoryStream();
        var writer = new BinaryWriter(buffer);
        var reader = new BinaryReader(buffer);
        foreach (var type in new[] { typeof(MatchState), typeof(RoundClock), typeof(RoundResult),
            typeof(ArenaEvents), typeof(PlayerDeployment), typeof(Sprint2.Robots.Shooting.RobotAttack),
            typeof(Unity.Transforms.LocalTransform), typeof(Sprint2.WorldObjects.Combat.CombatHealth) })
        {
            stream.GetMethod("Put", flags).MakeGenericMethod(type).Invoke(null, new object[] { writer, Activator.CreateInstance(type) });
            writer.Write(1234);
            buffer.Position = 0;
            stream.GetMethod("Take", flags).MakeGenericMethod(type).Invoke(null, new object[] { reader });
            if (reader.ReadInt32() != 1234) throw new Exception(type.Name);
            buffer.SetLength(0);
        }

        var orderType = assembly.GetType("Sprint2.Multiplayer.PlayerOrder", true);
        var order = Activator.CreateInstance(orderType);
        orderType.GetField("Slot").SetValue(order, 2);
        var book = new RuleBook();
        book.Place(new Vector2(3, 5), 11001);
        orderType.GetField("Points").SetValue(order, book.Points);
        var copy = JsonUtility.FromJson(JsonUtility.ToJson(order), orderType);
        if ((int)orderType.GetField("Slot").GetValue(copy) != 2 ||
            !JsonUtility.ToJson(copy).Contains("11001")) throw new Exception("Order");
        var serializer = assembly.GetTypes().Single(t => t.Name.EndsWith("_LanPacketSerializer"));
        CheckSnapshots(assembly.GetType("Sprint2.Multiplayer.ArenaReplica", true));
        typeof(LanChecks).GetMethod(nameof(PacketRoundTrip), BindingFlags.Static | BindingFlags.NonPublic)
            .MakeGenericMethod(assembly.GetType("Sprint2.Multiplayer.LanPacket", true),
                assembly.GetType("Sprint2.Multiplayer.Message", true), serializer).Invoke(null, null);

        EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity");
        var ids = UnityEngine.Object.FindObjectsByType<WallAuthoring>(FindObjectsSortMode.None).Select(x => x.ObjectId)
            .Concat(UnityEngine.Object.FindObjectsByType<ArenaDividerAuthoring>(FindObjectsSortMode.None)
                .Where(x => x.Rotates).Select(x => x.ObjectId)).ToArray();
        if (ids.Length == 0 || ids.Distinct().Count() != ids.Length || ids.Contains(0))
            throw new Exception("Wall IDs " + string.Join(",", ids));
        return "NetCode binary RPC, reversed deltas, orders, coding clock, interpolation, bursts, shot identity and wall IDs OK: " + ids.Length;
    }

    private static void CheckSnapshots(Type replica)
    {
        using var world = new World("Saved LAN frames", WorldFlags.Editor);
        var em = world.EntityManager;
        world.GetOrCreateSystemManaged<Sprint2.Composition.RobotSimulationGroup>();
        world.GetOrCreateSystemManaged<Sprint2.Programming.Execution.ProgramExecutorSystem>();
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundClock), typeof(ArenaEvents), typeof(RoundResult));
        var projectile = em.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
        var splash = em.CreateEntity(typeof(Prefab), typeof(LocalTransform));
        em.SetComponentData(projectile, new PaintProjectile { SplashPrefab = splash });
        var wall = em.CreateEntity(typeof(Sprint2.WorldObjects.Selection.ObjectReferenceId), typeof(LocalTransform));
        em.SetComponentData(wall, new Sprint2.WorldObjects.Selection.ObjectReferenceId { Value = 1 });
        em.SetComponentData(wall, LocalTransform.Identity);
        var robot = em.CreateEntity(typeof(Prefab), typeof(Sprint2.Robots.Shooting.RobotWeapon));
        em.SetComponentData(robot, new Sprint2.Robots.Shooting.RobotWeapon { BulletPrefab = projectile });
        em.AddBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = robot });
        em.AddBuffer<PlayerDeployment>(match).Add(default);
        var cell = em.CreateEntity(typeof(Sprint2.Arena.Cells.ArenaCell), typeof(Sprint2.Arena.Cells.CellOwner));
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var arena = Activator.CreateInstance(replica, flags, null, new object[] { world, match }, null);
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        using var reader = new BinaryReader(buffer);
        for (int i = 0; i < 80; i++)
        {
            buffer.SetLength(0);
            var clock = new RoundClock { Elapsed = 120, Coding = new CodingPhase
                { Age = i * .5, Paused = i * .5, Window = new CodingWindow { Seconds = 60, CountStep = 1 } } };
            em.SetComponentData(match, clock);
            em.SetComponentData(cell, new Sprint2.Arena.Cells.CellOwner { Value = Sprint2.Arena.Cells.TerritoryOwner.Red });
            replica.GetMethod("Write", flags).Invoke(arena, new object[] { writer });
            buffer.Position = 0;
            em.SetComponentData(match, default(RoundClock));
            em.SetComponentData(cell, default(Sprint2.Arena.Cells.CellOwner));
            replica.GetMethod("Read", flags).Invoke(arena, new object[] { reader });
            var copy = em.GetComponentData<RoundClock>(match);
            if (buffer.Position != buffer.Length || copy.Coding.Remaining != clock.Coding.Remaining ||
                em.GetComponentData<Sprint2.Arena.Cells.CellOwner>(cell).Value != Sprint2.Arena.Cells.TerritoryOwner.Red)
                throw new Exception("Frame " + i);
        }

        void SetTime(double time) => world.SetTime(new Unity.Core.TimeData(time, 0.016f));
        LocalTransform Pose(float x, float degrees) => LocalTransform.FromPositionRotation(
            new float3(x, 0, 0), quaternion.RotateZ(math.radians(degrees)));

        byte[] Save(double time, LocalTransform pose)
        {
            SetTime(time);
            em.SetComponentData(wall, pose);
            buffer.SetLength(0);
            replica.GetMethod("Write", flags).Invoke(arena, new object[] { writer });
            return buffer.ToArray();
        }

        void Receive(double time, byte[] bytes)
        {
            SetTime(time);
            using var input = new BinaryReader(new MemoryStream(bytes));
            replica.GetMethod("Read", flags).Invoke(arena, new object[] { input });
            if (input.BaseStream.Position != bytes.Length) throw new Exception("Unread snapshot bytes");
        }

        void Render(double time, float expected)
        {
            SetTime(time);
            replica.GetMethod("Interpolate", flags).Invoke(arena, null);
            float x = em.GetComponentData<LocalTransform>(wall).Position.x;
            if (math.abs(x - expected) > 0.002f) throw new Exception($"Wall at {time}: {x} vs {expected}");
        }

        em.SetComponentData(match, default(RoundClock));
        var first = em.Instantiate(projectile);
        var second = em.Instantiate(projectile);
        em.SetComponentData(first, Pose(50, 0));
        em.SetComponentData(second, Pose(10, 0));
        var start = Save(1, Pose(0, 170));
        em.DestroyEntity(first);
        em.SetComponentData(second, Pose(12, 0));
        var end = Save(1.08, Pose(2, -170));
        em.DestroyEntity(second);
        em.SetComponentData(match, new MatchState { RoundNumber = 2 });
        var nextRound = Save(1.16, Pose(100, 0));
        em.SetComponentData(match, default(MatchState));

        Receive(11, start);
        Render(11, 0);
        Receive(11.095, end);
        Render(11.1408, 1);
        if (math.abs(em.GetComponentData<LocalTransform>(wall).Rotation.value.w) > 0.001f)
            throw new Exception("Rotation took the long path");
        using var shots = em.CreateEntityQuery(typeof(PaintProjectile), typeof(LocalTransform));
        using var poses = shots.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);
        if (poses.Length != 2 || !poses.ToArray().Any(p => math.abs(p.Position.x - 11) < 0.002f))
            throw new Exception("Shot order changed");
        Render(11.3, 2);
        if (shots.CalculateEntityCount() != 1) throw new Exception("Shot lifetime");
        Receive(11.31, nextRound);
        Render(11.31, 100);
        if (shots.CalculateEntityCount() != 0) throw new Exception("Stale round shots");

        Receive(12, start.Take(start.Length - 17).ToArray());
        Render(12, 0);
        if (shots.CalculateEntityCount() != 2) throw new Exception("Legacy snapshot");

        typeof(LanChecks).GetMethod(nameof(AddBurst), BindingFlags.Static | BindingFlags.NonPublic)
            .MakeGenericMethod(replica.Assembly.GetType("Sprint2.WorldObjects.Paint.PaintBurst", true))
            .Invoke(null, new object[] { em, match });
        var impact = Save(2, Pose(10, 0));
        var after = Save(2.4, Pose(10, 0));
        if (impact.Length - after.Length != 24) throw new Exception("Burst not drained exactly once");
        Receive(13, impact);
        Render(13, 10);
        using var effects = em.CreateEntityQuery(typeof(ColorAffiliation), typeof(LocalTransform));
        if (effects.CalculateEntityCount() != 11) throw new Exception("Expected nine drops and two shots");
        Receive(13.4, after);
        Render(13.6, 10);
        if (effects.CalculateEntityCount() != 2) throw new Exception("Expired drops");

        for (int i = 0; i <= 120; i++)
        {
            double time = 4 + i / 30.0;
            Receive(10 + time, Save(time, Pose((float)time, 0)));
            replica.GetMethod("Interpolate", flags).Invoke(arena, null);
        }
        float lag = 8 - em.GetComponentData<LocalTransform>(wall).Position.x;
        if (lag < .049f || lag > .055f) throw new Exception("Stable 30 Hz delay " + lag);
    }

    private static void AddBurst<T>(EntityManager em, Entity match) where T : unmanaged, IBufferElementData
    {
        object item = default(T);
        typeof(T).GetField("Time").SetValue(item, 1.99);
        typeof(T).GetField("Seed").SetValue(item, 123u);
        typeof(T).GetField("Color").SetValue(item, AffiliationColor.Red);
        em.AddBuffer<T>(match).Add((T)item);
    }

    private static void PacketRoundTrip<T, TKind, TSerializer>()
        where T : unmanaged, IRpcCommand
        where TSerializer : struct, IRpcCommandSerializer<T>
    {
        var type = typeof(T).Assembly.GetType("Sprint2.Multiplayer.LanPackets", true);
        var session = typeof(T).Assembly.GetType("Sprint2.Multiplayer.LanSession", true);
        var network = session.GetProperty("Network", BindingFlags.Static | BindingFlags.NonPublic);
        var methods = BindingFlags.Instance | BindingFlags.NonPublic;
        using var world = new World("Offline RPC test", WorldFlags.Editor);
        var data = new byte[16384];
        new System.Random(11).NextBytes(data);
        var kind = Enum.Parse(typeof(TKind), "State");
        int calls = 0;
        Action<TKind, BinaryReader> consume = (tag, reader) =>
        {
            if (!tag.Equals(kind) || !reader.ReadBytes(data.Length).SequenceEqual(data)) throw new Exception("Payload");
            calls++;
        };
        try
        {
            network.SetValue(null, world);
            var sender = Activator.CreateInstance(type);
            var receiver = Activator.CreateInstance(type);
            var serializer = default(TSerializer);
            using var query = world.EntityManager.CreateEntityQuery(typeof(T));
            void RoundTrip(string name, bool fragmented = false)
            {
                kind = Enum.Parse(typeof(TKind), name);
                int expected = calls + 1;
                Action<BinaryWriter> write = writer => writer.Write(data);
                type.GetMethod("Send", methods).Invoke(sender, new object[] { Entity.Null, kind, write });
                using var parts = query.ToComponentDataArray<T>(Allocator.Temp);
                if (fragmented && parts.Length < 2) throw new Exception("Expected fragmentation");
                for (int i = parts.Length - 1; i >= 0; i--)
                {
                    var writer = new DataStreamWriter(600, Allocator.Temp);
                    serializer.Serialize(ref writer, default, parts[i]);
                    if (writer.HasFailedWrites) throw new Exception("Wire size");
                    var reader = new DataStreamReader(writer.AsNativeArray());
                    T decoded = default;
                    serializer.Deserialize(ref reader, default, ref decoded);
                    type.GetMethod("Receive", methods).Invoke(receiver, new object[] { decoded, consume });
                }
                world.EntityManager.DestroyEntity(query);
                if (calls != expected) throw new Exception("Missing or repeated frame");
            }

            RoundTrip("State", true);
            data[0] ^= 128;
            data[7] ^= 91;
            data[^1] ^= 23;
            RoundTrip("State");
            RoundTrip("State");
            Array.Resize(ref data, 123);
            RoundTrip("State");
            data = new byte[90000];
            RoundTrip("Order");
            RoundTrip("State");
            new System.Random(17).NextBytes(data);
            RoundTrip("State", true);
            data = Array.Empty<byte>();
            RoundTrip("Ack");
            RoundTrip("State");
        }
        finally { network.SetValue(null, null); }
    }
}
