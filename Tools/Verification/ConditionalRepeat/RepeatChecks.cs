using System;
using System.Collections.Generic;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using UBlockly;
using Unity.Entities;
using UnityEditor;

public static class RepeatChecks
{
    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode required");
        Blockly.Dispose();
        Blockly.Init();
        var workspace = new Workspace();
        try
        {
            var loop = workspace.NewBlock("unit_repeat");
            loop.SetFieldValue("COUNT", "7");
            loop.SetFieldValue("MODE", "CONDITION");
            Require(loop.GetField("COUNT") == null && loop.GetInput("CONDITION").Connection.Check.Contains("Bool"), "Condition socket");
            var condition = workspace.NewBlock("unit_bool");
            condition.SetFieldValue("VALUE", "FALSE");
            loop.GetInput("CONDITION").Connection.Connect(condition.OutputConnection);
            string xml = Xml.DomToText(Xml.WorkspaceToDom(workspace));
            workspace.Clear();
            Xml.DomToWorkspace(Xml.TextToDom(xml), workspace);
            loop = workspace.GetTopBlocks(false)[0];
            Require(loop.GetFieldValue("MODE") == "CONDITION" && loop.GetInputTargetBlock("CONDITION") != null, "Condition roundtrip");
            loop.SetFieldValue("MODE", "COUNT");
            Require(loop.GetFieldValue("COUNT") == "7" && loop.GetInput("CONDITION") == null, "Count restored");
            Require(BlockResMgr.Get().LoadBlockViewPrefab("unit_repeat") != null, "Saved prefab");
        }
        finally { workspace.Dispose(); }

        string prefix = "<xml><block type='unit_state'><field name='NAME'>Main</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>";
        string suffix = "</next></block></xml>";
        Require(BlockProgramCompiler.TryCompile(prefix + "<block type='unit_repeat'><field name='COUNT'>7</field></block>" + suffix,
            out var legacy, out var error) && legacy.InitialState.Body.Commands[0] is RepeatCommand, "Legacy count program");
        Require(BlockProgramCompiler.TryCompile(prefix + "<block type='unit_repeat'><field name='MODE'>CONDITION</field><value name='CONDITION'><block type='unit_bool'><field name='VALUE'>FALSE</field></block></value></block>" + suffix,
            out var conditional, out error) && conditional.InitialState.Body.Commands[0] is WhileCommand, "Condition compilation");

        using var world = new World("Conditional repeat Edit Mode checks");
        var manager = world.EntityManager;
        var entity = manager.CreateEntity(typeof(ProgramExecutor));
        var execution = new ProgramExecution();
        manager.AddComponentObject(entity, execution);
        var executor = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var number = new VariableExpression<int>("n", "n");
        var increment = new VariableCommand("increment", "n", null,
            new ArithmeticExpression("add", ArithmeticOperator.Add, number, new LiteralExpression<int>("one", 1)));
        var less = new ComparisonExpression("less", ComparisonOperator.Less, number, new LiteralExpression<int>("three", 3));
        ExecuteLoop(execution, executor, new WhileCommand("while", less, Sequence(increment)));
        Require((int)execution.Variables["n"] == 3 && execution.CurrentState == "Idle", "Condition reevaluated and loop exits");
        ExecuteLoop(execution, executor, new WhileCommand("false", new LiteralExpression<bool>("false", false), Sequence(increment)));
        Require((int)execution.Variables["n"] == 0, "False condition skips body");
        ExecuteLoop(execution, executor, new WhileCommand("outer", less, Sequence(
            new WhileCommand("inner", new LiteralExpression<bool>("true", true), Sequence(new BreakCommand("break"))), increment)));
        Require((int)execution.Variables["n"] == 3 && execution.CurrentState == "Idle", "Break exits nearest while");
        ExecuteLoop(execution, executor, new WhileCommand("empty", new LiteralExpression<bool>("true", true), Sequence()));
        Require(execution.CurrentState == "Main" && execution.Warning == null, "Empty true loop yields");
        return "PASS: mode switching, Bool socket, XML roundtrip, count restoration, legacy programs, saved prefab, condition reevaluation, false condition, nested break and empty loop. No Play Mode.";
    }

    private static void ExecuteLoop(ProgramExecution execution, ProgramExecutorSystem executor, Command loop)
    {
        var states = new Dictionary<string, ProgramState>
        {
            ["Main"] = new ProgramState("main", "Main", Sequence(loop)),
            ["Idle"] = new ProgramState("idle", "Idle", Sequence())
        };
        execution.SetProgram(new RobotProgram(states, "Main", "Idle"));
        execution.Variables["n"] = 0;
        for (int tick = 0; tick < 12; tick++) executor.Update();
        Require(execution.Warning == null, execution.Warning);
    }

    private static SequenceCommand Sequence(params Command[] commands) => new SequenceCommand("body", new List<Command>(commands));
    private static void Require(bool passed, string message)
    {
        if (!passed) throw new Exception(message);
    }
}
