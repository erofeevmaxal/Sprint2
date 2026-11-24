using Unity.Entities;

namespace Sprint2.Match
{
    public struct RoundResult : IComponentData
    {
        public bool Counted;
        public int BlueCells;
        public int RedCells;
        public int BlueFigurePaint;
        public int RedFigurePaint;
        public int TotalPoints;

        public int BlueScore => BlueCells + BlueFigurePaint;
        public int RedScore => RedCells + RedFigurePaint;
    }
}
