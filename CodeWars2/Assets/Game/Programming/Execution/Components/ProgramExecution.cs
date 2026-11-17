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
        public readonly Dictionary<string, object> Variables = new Dictionary<string, object>();
        public string LastActionResult;
        public bool LastActionSucceeded;
        internal readonly ProgramRequestState Request = new ProgramRequestState();
        internal bool CanRequest;
        internal bool AwaitingPlayer;
        internal double ResumeAt = double.NaN;
        internal ProgramMovement Movement;
        internal readonly Dictionary<string, ProgramMovement> Explorations = new();
        internal double PushStarted = double.NaN;
        internal Unity.Mathematics.float2 PushDirection;
        internal bool ShotQueued;
        internal uint ShotsBefore;

        public void SetProgram(RobotProgram program)
        {
            Program = program;
            Warning = null;
            Waiting = false;
            SourceBlockId = null;
            Frames.Clear();
            Variables.Clear();
            LastActionResult = null;
            LastActionSucceeded = false;
            Request.Reset();
            CanRequest = true;
            AwaitingPlayer = false;
            ResumeAt = double.NaN;
            Movement = null;
            Explorations.Clear();
            PushStarted = double.NaN;
            ShotQueued = false;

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
        public string LoopSource;

        public ExecutionFrame(SequenceCommand sequence, int remaining, string loopSource = null)
        {
            Sequence = sequence;
            Index = 0;
            Remaining = remaining;
            LoopSource = loopSource;
        }
    }
}
