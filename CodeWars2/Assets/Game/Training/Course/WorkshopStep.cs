using Sprint2.Match;
using Sprint2.Programming.Rules;
using UnityEngine;

namespace Sprint2.Training
{
    internal enum WorkshopPart { Row, Kind, Target, Marker, End, Amount, Area, Priority, Challenge }

    // A position in the player's real program. Column -1 refers to the condition.
    internal readonly struct WorkshopStep
    {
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
            if (Column < 0) return line.Test;
            return Column < line.Actions.Count ? line.Actions[Column] : null;
        }

        internal bool Reached(RuleProgram program, RuleBook book, Waypoint shelter)
        {
            if (Row >= program.Lines.Count) return false;
            if (Part == WorkshopPart.Row) return true;
            if (Part == WorkshopPart.Priority) return program.Lines[0].Test.Kind == (BlockKind)Value;
            if (Part == WorkshopPart.Challenge) return CourseRules.Matches(CourseTask.PatrolDefense, program, book);
            var block = Block(program);
            if (block == null) return false;
            switch (Part)
            {
                case WorkshopPart.Kind: return block.Kind == (BlockKind)Value;
                case WorkshopPart.Amount: return block.Amount == Value;
                case WorkshopPart.Area: return block.Area == (ExploreArea)Value;
                case WorkshopPart.Target:
                    return block.Target == (RuleTarget)Value || (block.Target == RuleTarget.Condition && Column >= 0 &&
                        program.Lines[Row].Test.Kind == BlockKind.Nearby &&
                        program.Lines[Row].Test.Target == (RuleTarget)Value);
                case WorkshopPart.Marker:
                case WorkshopPart.End:
                    if (block.HasTarget && block.Target != RuleTarget.Point) return false;
                    var marker = book.Find(Part == WorkshopPart.End ? block.End : block.Point);
                    if (marker == null) return false;
                    if (Value == 2) return marker == shelter;
                    var expected = (Vector2)(Value == 0 ? TrainingArena.WaypointA : TrainingArena.WaypointB);
                    return Vector2.Distance(expected, marker.Position) <= CourseRules.MarkerTolerance;
                default: return false;
            }
        }
    }
}
