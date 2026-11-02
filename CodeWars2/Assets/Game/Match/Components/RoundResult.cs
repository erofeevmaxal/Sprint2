using Unity.Entities;

namespace Sprint2.Match
{
    public struct RoundResult : IComponentData
    {
        public bool Counted;
        public int BlueCells;
        public int RedCells;
    }
}
