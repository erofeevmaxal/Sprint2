using System.Collections.Generic;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    public sealed class ProgramExecution : IComponentData
    {
        public RobotProgram Program;
        public string CurrentState;
        public string SourceBlockId;
        public string Warning;
        public bool Waiting;
        public readonly List<ExecutionFrame> Frames = new List<ExecutionFrame>();

        public void SetProgram(RobotProgram program)
        {
            Program = program;
            Warning = null;
            Waiting = false;
            SourceBlockId = null;
            Frames.Clear();

            if (program != null) EnterState(program.InitialState);
        }

        public void EnterState(ProgramState state)
        {
            CurrentState = state.Name;
            Frames.Clear();
            Frames.Add(new ExecutionFrame(state.Body, 1));
        }
    }

    public struct ExecutionFrame
    {
        public SequenceCommand Sequence;
        public int Index;
        public int Remaining;

        public ExecutionFrame(SequenceCommand sequence, int remaining)
        {
            Sequence = sequence;
            Index = 0;
            Remaining = remaining;
        }
    }
}
