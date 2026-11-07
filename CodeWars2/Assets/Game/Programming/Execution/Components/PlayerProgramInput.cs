using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Execution
{
    internal enum PlayerRequestKind : byte { None, Point, Object }

    internal struct PlayerProgramInput : IComponentData
    {
        internal uint Sequence;
        internal PlayerRequestKind Kind;
        internal float2 Point;
        internal int ObjectId;
    }
}
