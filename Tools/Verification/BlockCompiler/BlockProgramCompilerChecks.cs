using System;
using System.Collections.Generic;
using System.IO;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;

public static class BlockProgramCompilerChecks
{
    public static string[] Run()
    {
        var checks = new List<string>();
#if UNITY_EDITOR
        string fixture = Path.Combine(UnityEngine.Application.dataPath, "../../Tools/Verification/BlockCompiler/NestedProgram.xml");
#else
        string fixture = Path.Combine(AppContext.BaseDirectory, "NestedProgram.xml");
#endif
        var example = Compile(File.ReadAllText(fixture));
        Require(example.States.Count == 2 && example.InitialState.Name == "Начало"
            && example.DefaultState.Name == "Патруль", "State selection");

        var timed = (MoveCommand)example.InitialState.Body.Commands[0];
        Require(timed.Limit == MoveLimit.Seconds && timed.Amount == 2 && timed.SourceBlockId == "start-move",
            "Timed movement and source mapping");
        Require(((ChangeStateCommand)example.InitialState.Body.Commands[1]).TargetStateName == "Патруль",
            "Forward reference to another state");

        var repeat = (RepeatCommand)example.DefaultState.Body.Commands[0];
        var distance = (MoveCommand)repeat.Body.Commands[0];
        var branch = (IfCommand)repeat.Body.Commands[1];
        Require(repeat.Count == 4 && repeat.Body.Commands.Count == 2
            && distance.Limit == MoveLimit.DistanceOrCollision && distance.Amount == 3, "Nested loop remains a tree");
        Require(((LiteralExpression<bool>)branch.Condition).Value
            && ((TurnCommand)branch.Then.Commands[0]).Degrees == 90
            && ((TurnCommand)branch.Else.Commands[0]).Degrees == -90, "Both conditional branches and signed rotation");
        checks.Add("Example: states, both movement modes, rotation, loop, if/else, transition, source IDs.");

        var empty = Compile(Document(""));
        Require(ReferenceEquals(empty.InitialState, empty.DefaultState)
            && empty.InitialState.Body.Commands.Count == 0, "One state can have both markers and an empty body");
        checks.Add("One state can be initial and default; empty sequences are valid.");

        string condition = "<block type='unit_logic' id='logic'><field name='OP'>AND</field>"
            + "<value name='A'><block type='unit_compare'><field name='OP'>GT</field>"
            + "<value name='A'><block type='unit_math'><field name='OP'>ADD</field>"
            + "<value name='A'><shadow type='unit_int'><field name='VALUE'>1</field></shadow>"
            + "<block type='unit_int'><field name='VALUE'>3</field></block></value>"
            + "<value name='B'><block type='unit_int'><field name='VALUE'>2</field></block></value></block></value>"
            + "<value name='B'><block type='unit_int'><field name='VALUE'>4</field></block></value></block></value>"
            + "<value name='B'><block type='unit_not'><value name='VALUE'><block type='unit_bool'>"
            + "<field name='VALUE'>FALSE</field></block></value></block></value></block>";
        var conditional = (IfCommand)Compile(Document("<block type='unit_if'><value name='CONDITION'>"
            + condition + "</value></block>")).InitialState.Body.Commands[0];
        var logical = (LogicalExpression)conditional.Condition;
        var comparison = (ComparisonExpression)logical.Left;
        var arithmetic = (ArithmeticExpression)comparison.Left;
        Require(logical.Operator == LogicalOperator.And && comparison.Operator == ComparisonOperator.Greater
            && arithmetic.Operator == ArithmeticOperator.Add && ((LiteralExpression<int>)arithmetic.Left).Value == 3
            && logical.Right is NotExpression && conditional.Else.Commands.Count == 0, "Expression tree");
        checks.Add("Typed expression tree; connected values override shadows; empty else is valid.");

        string skipped = "<block type='unsupported' disabled='true'><statement name='BODY'>"
            + "<block type='unsupported'/></statement><next><block type='unit_turn'>"
            + "<field name='DEGREES'>-22.5</field></block></next></block>";
        var enabled = Compile(Document(skipped)).InitialState.Body.Commands;
        Require(enabled.Count == 1 && ((TurnCommand)enabled[0]).Degrees == -22.5f, "Disabled commands");
        Compile(Document("").Replace("</xml>", "<block type='unsupported'/></xml>"));
        Compile(Document("").Replace("<xml>", "<xml xmlns='https://developers.google.com/blockly/xml'>"));
        checks.Add("Disabled subtrees and unattached blocks are skipped; XML namespaces are supported.");

        Reject("<xml>", "");
        Reject("<xml/>", "");
        Reject(Document("").Replace("name='INITIAL'>TRUE", "name='INITIAL'>FALSE"), "");
        Reject(Document("").Replace("name='DEFAULT'>TRUE", "name='DEFAULT'>FALSE"), "");
        Reject("<xml>" + State("A", "TRUE", "TRUE", "", "first")
            + State("A", "FALSE", "FALSE", "", "duplicate") + "</xml>", "duplicate");
        Reject("<xml>" + State("A", "TRUE", "TRUE", "", "first")
            + State("B", "TRUE", "FALSE", "", "duplicate") + "</xml>", "duplicate");
        Reject("<xml>" + State("A", "TRUE", "TRUE", "", "first")
            + State("B", "FALSE", "TRUE", "", "duplicate") + "</xml>", "duplicate");
        Reject("<xml>" + State(" ", "TRUE", "TRUE", "", "blank") + "</xml>", "blank");
        Reject(Document("<block type='unit_change_state' id='missing'><field name='STATE'>Missing</field></block>"), "missing");
        Reject(Document("<block type='unit_repeat' id='loop'><field name='COUNT'>1.5</field></block>"), "loop");
        Reject(Document("<block type='unit_repeat' id='loop'><field name='COUNT'>65</field></block>"), "loop");
        Reject(Document("<block type='unit_move_seconds' id='move'><field name='SECONDS'>-1</field></block>"), "move");
        Reject(Document("<block type='unit_move_distance' id='move'><field name='DISTANCE'>NaN</field></block>"), "move");
        Reject(Document("<block type='unit_move_distance' id='move'><field name='DISTANCE'>Infinity</field></block>"), "move");
        Reject(Document("<block type='unit_turn' id='turn'/>"), "turn");
        Reject(Document("<block type='unit_if' id='if'/>"), "if");
        Reject(Document("<block type='unit_if'><value name='CONDITION'><block type='unit_int' id='wrong'>"
            + "<field name='VALUE'>1</field></block></value></block>"), "wrong");
        Reject(Document("<block type='unit_forward' id='retired'/>"), "retired");
        checks.Add("Invalid documents, state markers/names/targets, parameters, condition types and retired blocks are rejected.");

        return checks.ToArray();
    }

    private static RobotProgram Compile(string xml)
    {
        if (!BlockProgramCompiler.TryCompile(xml, out var program, out var error))
            throw new Exception(error.SourceBlockId + ": " + error.Message);

        return program;
    }

    private static void Reject(string xml, string blockId)
    {
        Require(!BlockProgramCompiler.TryCompile(xml, out var program, out var error)
            && program == null && error != null && error.SourceBlockId == blockId
            && error.Message.Length > 0, "Expected compilation error at block " + blockId);
    }

    private static string Document(string body) => "<xml>" + State("Main", "TRUE", "TRUE", body, "main") + "</xml>";

    private static string State(string name, string initial, string fallback, string body, string id)
    {
        return "<block type='unit_state' id='" + id + "'><field name='NAME'>" + name + "</field>"
            + "<field name='INITIAL'>" + initial + "</field><field name='DEFAULT'>" + fallback + "</field>"
            + (body.Length == 0 ? "" : "<next>" + body + "</next>") + "</block>";
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
