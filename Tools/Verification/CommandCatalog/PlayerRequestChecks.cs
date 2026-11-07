using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Expressions;
using Sprint2.WorldObjects.Selection;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;

public static class PlayerRequestChecks
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Type InputType = typeof(ProgramExecution).Assembly
        .GetType("Sprint2.Programming.Execution.PlayerProgramInput", true);
    private static readonly MethodInfo SetInput = typeof(EntityManager).GetMethods()
        .Single(method => method.Name == "SetComponentData" && method.IsGenericMethodDefinition &&
            method.GetParameters().Length == 2 && method.GetParameters()[0].ParameterType == typeof(Entity))
        .MakeGenericMethod(InputType);

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        using var world = new World("Program player request verification");
        var manager = world.EntityManager;
        var state = manager.CreateEntity(typeof(MatchState));
        manager.SetComponentData(state, new MatchState { Running = true, RequestCooldownSeconds = 5 });
        var cell = manager.CreateEntity(typeof(ArenaCell));
        manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(2, 3) });
        var robot = manager.CreateEntity(typeof(LocalTransform), typeof(ColorAffiliation), typeof(ObjectReferenceId));
        manager.SetComponentData(robot, new ObjectReferenceId { Value = 8 });

        var left = Executor(manager, robot, 0, "Position", "unit_request_point");
        var right = Executor(manager, robot, 1, "Object", "unit_request_object");
        var system = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        void Tick(double elapsed)
        {
            world.SetTime(new TimeData(elapsed, 1f / 60));
            system.Update();
        }

        Tick(1);
        Require(Pending(left.Execution) == "Point" && Pending(right.Execution) == "Object",
            "Both programs must be able to request independently.");
        Answer(manager, left.Entity, left.Execution, "Point", new float2(2.25f, 3.5f), 0);
        Tick(2);
        Require(left.Execution.Variables["answer"] is PositionValue point && point.X == 2.25f && point.Y == 3.5f,
            "The point did not reach the connected expression.");
        Require(Pending(right.Execution) == "Object" && !right.Execution.Variables.ContainsKey("answer"),
            "The first answer changed the second robot's request.");
        Answer(manager, right.Entity, right.Execution, "Object", default, 8);
        Tick(3);
        Require(right.Execution.Variables["answer"] is ObjectToken token && token.Id == 8,
            "The clicked object did not reach the connected expression.");
        Tick(7.2);
        Require((bool)ReadField(left.Execution, "CanRequest") && !(bool)ReadField(right.Execution, "CanRequest"),
            "The cooldowns were shared or started at the wrong time.");
        Tick(8.2);
        Require((bool)ReadField(right.Execution, "CanRequest"), "The second cooldown did not finish.");

        return "PASS: two suspended programs resume independently with typed answers and separate cooldowns.";
    }

    private static (Entity Entity, ProgramExecution Execution) Executor(EntityManager manager, Entity robot, int slot,
        string type, string requestBlock)
    {
        string xml = $@"<xml>
          <block type='unit_state'><field name='NAME'>Start</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>FALSE</field>
          <next><block type='unit_create'><field name='NAME'>answer</field><field name='TYPE'>{type}</field>
          <value name='VALUE'><block type='{requestBlock}'/></value></block></next></block>
          <block type='unit_state'><field name='NAME'>Idle</field><field name='INITIAL'>FALSE</field><field name='DEFAULT'>TRUE</field></block>
          </xml>";
        Require(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
        var executor = manager.CreateEntity(typeof(ProgramExecutor), ComponentType.ReadWrite(InputType));
        manager.SetComponentData(executor, new ProgramExecutor { Robot = robot, ProgramSlot = slot });
        var execution = new ProgramExecution();
        execution.SetProgram(program);
        manager.AddComponentObject(executor, execution);
        return (executor, execution);
    }

    private static string Pending(ProgramExecution execution) => ReadField(ReadField(execution, "Request"), "Pending").ToString();

    private static void Answer(EntityManager manager, Entity entity, ProgramExecution execution, string kind, float2 point, int id)
    {
        var input = Activator.CreateInstance(InputType);
        var kindField = InputType.GetField("Kind", Fields);
        kindField.SetValue(input, Enum.Parse(kindField.FieldType, kind));
        InputType.GetField("Point", Fields).SetValue(input, point);
        InputType.GetField("ObjectId", Fields).SetValue(input, id);
        InputType.GetField("Sequence", Fields).SetValue(input, ReadField(ReadField(execution, "Request"), "Sequence"));
        SetInput.Invoke(manager, new[] { (object)entity, input });
    }

    private static object ReadField(object instance, string name) => instance.GetType().GetField(name, Fields).GetValue(instance);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
