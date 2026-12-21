using System;
using System.IO;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

public static class RobotRulesChecks
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
    }

    public static string Run()
    {
        using var world = new World("Robot rule checks", WorldFlags.Editor);
        world.GetOrCreateSystemManaged<Sprint2.Composition.RobotSimulationGroup>();
        world.GetOrCreateSystemManaged<DeploymentSystem>();
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var manager = world.EntityManager;

        Entity Unit(int player, float x, float hp)
        {
            var e = manager.CreateEntity(typeof(RobotIdentity), typeof(LocalTransform), typeof(CombatHealth));
            manager.SetComponentData(e, new RobotIdentity { Player = player });
            manager.SetComponentData(e, LocalTransform.FromPosition(x, 0, 0));
            manager.SetComponentData(e, new CombatHealth { Current = hp, Maximum = 90 });
            return e;
        }

        var self = Unit(1, 0, 10);
        Unit(0, 1, 10);
        Unit(1, 2, 60);
        var ally = Unit(1, 3, 59);
        Unit(1, 5, 20);
        var book = new RuleBook();
        var program = book.Add();
        foreach (int range in new[] { 3, 10 })
            program.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Health) { Amount = range },
                Actions = { new RuleBlock(range == 3 ? BlockKind.Shoot : BlockKind.Move) { Target = RuleTarget.Condition } }
            });
        RuleCompiler.Compile(program.Copy(), book);
        var test = program.Copy().Lines[0].Test;
        var matches = runner.GetType().GetMethod("Matches", Instance);
        object[] args = { test, book, self, Entity.Null };
        Check((bool)matches.Invoke(runner, args) && (Entity)args[3] == ally, "Nearest injured ally at radius");
        test.Amount = 2;
        Check(!(bool)matches.Invoke(runner, args), "Strict two thirds");

        test.SetTarget(RuleTarget.Self);
        test.HealthSixths = 6;
        Check(test.Valid(book, null), "Self health is a valid condition");
        Check((bool)matches.Invoke(runner, args) && (Entity)args[3] == self, "Self below 100%");

        manager.SetComponentData(self, new CombatHealth { Current = 90, Maximum = 90 });
        Check(!(bool)matches.Invoke(runner, args), "Full health ignores injured neighbors");
        test.AboveHealth = true;
        test.HealthSixths = 5;
        Check((bool)matches.Invoke(runner, args), "Self above five sixths");

        CheckRemote(world, runner, self);
        return "Health, distance, LAN markers and signals OK";
    }

    static void CheckRemote(World world, ProgramExecutorSystem runner, Entity robot)
    {
        var assembly = typeof(MatchState).Assembly;
        var remote = assembly.GetType("Sprint2.Multiplayer.RemoteOrders", true);
        var order = assembly.GetType("Sprint2.Multiplayer.PlayerOrder", true);
        var orders = Activator.CreateInstance(remote, Instance, null, new object[] { world }, null);
        var host = (RuleBook)remote.GetField("book", Instance).GetValue(orders);
        var book = new RuleBook();
        var mark = book.Place(new Vector2(3, 5));
        var draft = book.Add();
        draft.Lines.Add(new RuleLine { Test = new RuleBlock(BlockKind.Signal),
            Actions = { new RuleBlock(BlockKind.Move) { Point = mark.Id } } });

        void Send(string action, int slot = -1)
        {
            var data = Activator.CreateInstance(order);
            var field = order.GetField("Action");
            field.SetValue(data, Enum.Parse(field.FieldType, action));
            order.GetField("Slot").SetValue(data, slot);
            if (slot >= 0 || action == "Markers") order.GetField("Points").SetValue(data, book.Points);
            if (slot >= 0) order.GetField("Program").SetValue(data, JsonUtility.ToJson(draft));

            using var buffer = new MemoryStream();
            new BinaryWriter(buffer).Write(JsonUtility.ToJson(data));
            buffer.Position = 0;
            remote.GetMethod("Apply", Instance).Invoke(orders,
                new object[] { new BinaryReader(buffer), new MatchState { Running = true } });
        }

        Send("Place", 0);
        var original = host.Find(mark.Id);
        Check(original != null, "Initial marker");
        var execution = new ProgramExecution();
        execution.SetProgram(RuleCompiler.Compile(draft, host));
        bool Lost() => (bool)runner.GetType().GetMethod("LostObject", Instance).Invoke(runner, new object[] { execution });
        Send("Place");
        Check(!Lost(), "Unprogrammed deployment keeps target");
        Send("Assign", 0);
        Send("Place", 0);
        Check(host.Find(mark.Id) == original && !Lost(), "Existing marker preserved");
        foreach (bool expected in new[] { true, false })
        {
            Send("Signal");
            Check((bool)runner.GetType().GetMethod("SignalOn", Instance)
                .Invoke(runner, new object[] { 1, SignalColor.Red }) == expected, "Host toggle");
            Check((bool)runner.GetType().GetMethod("Receive", Instance)
                .Invoke(runner, new object[] { draft.Lines[0], robot, execution, null, false }) == expected,
                "Signal received after deployment");
        }
        book.Points.Clear();
        Send("Markers");
        Check(host.Find(mark.Id) == null && Lost(), "Explicit deletion");
    }
}
