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
        internal Command LastRuleStep;
        public string Warning;
        public bool Waiting;
        public readonly List<ExecutionFrame> Frames = new List<ExecutionFrame>();
        public readonly Dictionary<string, object> Variables = new Dictionary<string, object>();
        public string LastActionResult;
        public bool LastActionSucceeded;
        internal double ResumeAt = double.NaN;
        internal ProgramMovement Movement;
        internal readonly Dictionary<string, ProgramMovement> Explorations = new();
        internal readonly HashSet<Entity> PushedBlocks = new();
        internal double PushStarted = double.NaN;
        internal Unity.Mathematics.float2 PushDirection;
        public bool Stopped;
        public double LostAt = double.NegativeInfinity;
        internal Rules.ChooseLine RulesProgram;
        internal Rules.RuleLine ActiveLine;
        internal Rules.RuleSignal Received;
        internal readonly Dictionary<Rules.SignalColor, (Rules.RuleSignal Message, bool Switched)> SignalEvents = new();
        internal readonly Dictionary<Rules.RuleBlock, Entity> CombatEvents = new();
        internal bool ActiveSignalEvent;
        internal uint SignalSequence;
        internal uint AssignmentSequence;
        internal Rules.SignalColor SentColor;
        internal bool SentOff;
        internal readonly Dictionary<Rules.RuleAction, int> NextVertex = new();
        internal Rules.RuleAction Path;
        internal Entity ConditionTarget;
        internal Unity.Mathematics.float2 ConditionPosition;
        internal Rules.RuleAction Destination;
        internal Rules.RuleAction PlaceSearch;
        internal double NextPlaceSearch;
        internal uint ExploreIndex;
        internal bool ShotQueued;
        internal uint ShotsBefore;

        public void SetProgram(RobotProgram program)
        {
            Program = program;
            Stopped = false;
            LostAt = double.NegativeInfinity;
            RulesProgram = program?.InitialState.Body.Commands.Count > 0
                ? program.InitialState.Body.Commands[0] as Rules.ChooseLine : null;
            ActiveLine = null;
            Received = default;
            SignalEvents.Clear();
            CombatEvents.Clear();
            ActiveSignalEvent = false;
            NextVertex.Clear();
            Path = null;
            Warning = null;
            Waiting = false;
            SourceBlockId = null;
            LastRuleStep = null;
            Frames.Clear();
            Variables.Clear();
            LastActionResult = null;
            LastActionSucceeded = false;
            ResumeAt = double.NaN;
            Movement = null;
            Explorations.Clear();
            PushStarted = double.NaN;
            ConditionTarget = Entity.Null;
            ConditionPosition = default;
            Destination = null;
            PlaceSearch = null;
            ExploreIndex = 0;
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
