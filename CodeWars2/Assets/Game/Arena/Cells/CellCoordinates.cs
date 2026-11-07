using Unity.Mathematics;

namespace Sprint2.Arena.Cells
{
    // The existing arena grid has one-unit cells with lines at integer coordinates.
    public static class CellCoordinates
    {
        public static int2 FromPosition(float2 position) => (int2)math.floor(position);

        public static float2 Center(int2 coordinate) => (float2)coordinate + 0.5f;

        public const int BuildingSide = 2;

        public static float2 Snap(float2 position, int sideCells)
        {
            float half = sideCells * 0.5f;
            var snapped = math.floor(math.abs(position) - half + 0.5f) + half;
            return math.select(snapped, -snapped, position < 0);
        }
    }
}
