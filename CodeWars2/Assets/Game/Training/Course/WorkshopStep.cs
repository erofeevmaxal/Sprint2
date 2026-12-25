using Sprint2.Match;
using Sprint2.Programming.Rules;
using UnityEngine;

namespace Sprint2.Training
{
    internal enum WorkshopPart
    {
        Row, Kind, Target, Marker, Amount, Priority, Route, MoveTo, Straight, NearbySpace,
        Absolute, FaceRight, Green, SignalOn, SignalOff, FullPaint, HealthBelow, Fraction, Foreign,
        AtMost, Recharge, Interruptible
    }

    // A position in the player's real program. Negative columns refer to the two conditions.
    internal readonly struct WorkshopStep
    {
        internal const int SecondTest = -2;
        internal readonly WorkshopPart Part;
        internal readonly int Row, Column, Value;
        internal readonly string Instruction;

        internal WorkshopStep(WorkshopPart part, int row, int column, int value, string instruction)
        {
            Part = part;
            Row = row;
            Column = column;
            Value = value;
            Instruction = instruction;
        }

        internal RuleBlock Block(RuleProgram program)
        {
            if (Row >= program.Lines.Count) return null;
            var line = program.Lines[Row];
            if (Column == SecondTest) return line.Second;
            if (Column < 0) return line.Test;
            return Column < line.Actions.Count ? line.Actions[Column] : null;
        }

        internal bool Reached(RuleProgram program, RuleBook book, Waypoint shelter)
        {
            if (Row >= program.Lines.Count) return false;
            if (Part == WorkshopPart.Row) return true;
            if (Part == WorkshopPart.Priority) return program.Lines[0].Test.Kind == (BlockKind)Value;
            var block = Block(program);
            if (block == null) return false;
            switch (Part)
            {
                case WorkshopPart.Kind: return block.Kind == (BlockKind)Value;
                case WorkshopPart.Amount: return block.Amount == Value;
                case WorkshopPart.Target:
                    return block.Target == (RuleTarget)Value || (block.Target == RuleTarget.Condition && Column >= 0 &&
                        program.Lines[Row].Test.Sight && program.Lines[Row].Test.Target == (RuleTarget)Value);
                case WorkshopPart.Marker:
                    if (block.Kind != BlockKind.AtPoint && block.Target != RuleTarget.Point) return false;
                    var marker = book.Find(block.Point);
                    if (Value == 2) return shelter != null && marker == shelter;
                    return CourseRules.Near(marker, (Vector2)TrainingArena.WaypointA);
                case WorkshopPart.MoveTo: return !block.ForwardMove && !block.PathMove && !block.FreeNearby;
                case WorkshopPart.Straight: return block.Direct;
                case WorkshopPart.NearbySpace: return block.FreeNearby;
                case WorkshopPart.Route: return block.PathMove && block.End == 0 &&
                    CourseRules.DrawnRoute(book.Find(block.Point), book);
                case WorkshopPart.Absolute: return !block.RelativeTurn;
                case WorkshopPart.FaceRight: return block.Direction == TurnDirection.Right;
                case WorkshopPart.Green: return block.Signal == SignalColor.Green;
                case WorkshopPart.SignalOn: return block.Mode == SignalMode.On;
                case WorkshopPart.SignalOff: return block.SignalOff;
                case WorkshopPart.FullPaint: return block.Paint == PaintTest.Full;
                case WorkshopPart.HealthBelow: return !block.AboveHealth;
                case WorkshopPart.Fraction: return block.HealthSixths == Value;
                case WorkshopPart.Foreign: return !block.OwnZone;
                case WorkshopPart.AtMost: return !block.MinimumDistance;
                case WorkshopPart.Recharge: return !block.OnlyIfEnoughPaint;
                case WorkshopPart.Interruptible: return !block.WholePath;
                default: return false;
            }
        }
    }
}
