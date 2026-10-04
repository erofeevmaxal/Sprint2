using Unity.Entities;

namespace Sprint2.Programming
{
    public enum ProgramOp : byte
    {
        Int, Bool, Relation, Self, Position, PositionX, PositionY, EntityPosition, EntityType,
        Nearby, Load, Store, Add, Subtract, Multiply, Divide, Equal, Less, Greater, And, Or, Not,
        NewList, ListAdd, ListRemove, ListGet, ListCount, Jump, JumpFalse,
        Repeat, ForEach, NextLoop, Forward, Left, Right, Wait, TurnTo, Move
    }

    [InternalBufferCapacity(0)]
    public struct ProgramInstruction : IBufferElementData
    {
        public ProgramOp Op;
        public int Argument;
    }
}
