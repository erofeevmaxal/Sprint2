using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

namespace Sprint2.Programming
{
    public struct UnitProgram : IComponentData
    {
        public FixedString4096Bytes Code;
    }

    public struct ProgramExecution : IComponentData
    {
        public int Cursor;
        public int Round;
        public int NextList;
        public bool Halted;
    }

    public struct SubmitProgramsRequest : IRpcCommand
    {
        public int Round;
        public bool Ready;
        public FixedString4096Bytes Programs;
    }
}
