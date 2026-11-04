using Unity.Mathematics;

namespace Sprint2.Arena.Zones
{
    public static class ZoneBounds
    {
        public static int2 Minimum(float2 position, int sideCells)
            => (int2)math.floor(position - sideCells * 0.5f + 0.5f);

        public static bool Contains(int2 minimum, int sideCells, int2 cell)
            => math.all(cell >= minimum) && math.all(cell < minimum + sideCells);
    }
}
