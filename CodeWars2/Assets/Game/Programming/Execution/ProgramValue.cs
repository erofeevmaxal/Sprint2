using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming
{
    public enum ProgramType : byte { Int, Bool, Entity, Position, Relation, IntList, BoolList, EntityList, PositionList, RelationList }
    public enum EntityRelation { My, Enemy, Neutral }

    public struct GridPosition
    {
        public int X;
        public int Y;

        public GridPosition(int x, int y) { X = x; Y = y; }
        public int2 Coordinates => new int2(X, Y);
    }

    public struct ProgramValue
    {
        public ProgramType Type;
        public int Number;
        public Entity Entity;
        public GridPosition Position;

        public static ProgramValue Integer(int value) => new ProgramValue { Type = ProgramType.Int, Number = value };
        public static ProgramValue Boolean(bool value) => new ProgramValue { Type = ProgramType.Bool, Number = value ? 1 : 0 };
        public static ProgramValue Reference(Entity value) => new ProgramValue { Type = ProgramType.Entity, Entity = value };
        public static ProgramValue Cell(int x, int y) => new ProgramValue { Type = ProgramType.Position, Position = new GridPosition(x, y) };
        public bool IsList => Type >= ProgramType.IntList;
    }

    [InternalBufferCapacity(0)]
    public struct ProgramVariable : IBufferElementData { public ProgramValue Value; }

    [InternalBufferCapacity(0)]
    public struct ProgramStack : IBufferElementData { public ProgramValue Value; }

    [InternalBufferCapacity(0)]
    public struct ProgramListItem : IBufferElementData
    {
        public int List;
        public ProgramValue Value;
    }

    [InternalBufferCapacity(0)]
    public struct ProgramLoop : IBufferElementData
    {
        public int List;
        public int Index;
        public int Count;
        public int Variable;
    }
}
