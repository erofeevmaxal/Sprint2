using System;
using System.Collections.Generic;
using System.Reflection;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Rules;

public static class TurnDirectionChecks
{
    public static string Run()
    {
        var book = new RuleBook();
        var turn = new RuleBlock(BlockKind.Turn);
        var line = new RuleLine { Test = new RuleBlock(BlockKind.Always), Actions = { turn } };
        var draft = new RuleProgram { Lines = { line } };
        turn.SetTarget(RuleTarget.Direction);
        if (turn.RelativeTurn || turn.Direction != TurnDirection.Up || turn.NeedsPoint)
            throw new Exception("Unexpected turn defaults");

        int[] angles = { 0, 45, 90, 135, 180, -135, -90, -45 };
        foreach (bool relative in new[] { false, true })
        for (int i = 0; i < angles.Length; i++)
        {
            turn.Direction = (TurnDirection)i;
            turn.RelativeTurn = relative;
            var choose = RuleCompiler.Compile(draft, book).InitialState.Body.Commands[0];
            var field = choose.GetType().GetField("Lines", BindingFlags.Instance | BindingFlags.NonPublic);
            var lines = (List<(RuleLine, SequenceCommand)>)field.GetValue(choose);
            var command = (TurnCommand)lines[0].Item2.Commands[0];
            if (command.Absolute == relative || command.Degrees != angles[i])
                throw new Exception($"Wrong turn for {turn.Direction}, relative={relative}");
        }

        turn.Direction = (TurnDirection)8;
        if (line.Valid(book)) throw new Exception("Accepted invalid direction");
        turn.SetTarget(RuleTarget.Enemy);
        if (!line.Valid(book) || turn.DirectionTurn) throw new Exception("Cannot restore object target");
        if (line.Allows(new RuleBlock(BlockKind.Move), RuleTarget.Direction, book))
            throw new Exception("Direction exposed for move");
        return "PASS: turn defaults, 16 compiled turns, validation and switching targets";
    }
}
