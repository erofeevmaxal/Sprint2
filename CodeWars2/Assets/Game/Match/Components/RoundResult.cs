using Unity.Entities;

namespace Sprint2.Match
{
    public struct RoundResult : IComponentData
    {
        public bool Counted;
        public double NextSampleAt;
        public int BlueCells;
        public int RedCells;
        public int TotalPoints;
        public bool BlueBaseDestroyed;
        public bool RedBaseDestroyed;

        public int BlueScore => BlueCells;
        public int RedScore => RedCells;
        public int Winner => BlueBaseDestroyed && RedBaseDestroyed ? 0 :
            BlueBaseDestroyed ? -1 : RedBaseDestroyed ? 1 : BlueCells.CompareTo(RedCells);
    }
}
