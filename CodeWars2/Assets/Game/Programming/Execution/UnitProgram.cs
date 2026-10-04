using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

namespace Sprint2.Programming
{
    public struct UnitProgram : IComponentData
    {
        public FixedString512Bytes Code;
    }

    public struct ProgramExecution : IComponentData
    {
        public int Cursor;
        public int Round;
        public float Progress;
        public float3 From;
        public float3 To;
        public quaternion FromRotation;
        public quaternion ToRotation;
    }

    public struct SubmitProgramsRequest : IRpcCommand
    {
        public int Round;
        public bool Ready;
        public FixedString4096Bytes Programs;
    }
}
