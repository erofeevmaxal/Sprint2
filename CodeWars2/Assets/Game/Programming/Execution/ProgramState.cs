using Unity.Collections;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    public enum ProgramResult : byte
    {
        Ready,
        Running,
        Completed,
        WallBlocked
    }

    public struct ForwardInstruction : IBufferElementData
    {
        public FixedString128Bytes SourceBlockId;
    }

    public struct ProgramExecution : IComponentData
    {
        public int NextInstructionIndex;
        public ProgramResult Result;
    }

    public struct ProgramRequest : IComponentData
    {
        public bool Start;
        public bool Reset;
    }
}
