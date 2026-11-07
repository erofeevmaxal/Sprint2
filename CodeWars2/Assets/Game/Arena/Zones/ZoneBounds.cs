using Unity.Mathematics;

namespace Sprint2.Arena.Zones
{
    public static class ZoneBounds
    {
        public const float BorderOutset = 0.08f;

        public static int2 Minimum(float2 position, int sideCells)
            => (int2)math.floor(position - sideCells / 2);

        public static bool Contains(int2 minimum, int sideCells, int2 cell)
            => math.all(cell >= minimum) && math.all(cell < minimum + sideCells);
    }
}
