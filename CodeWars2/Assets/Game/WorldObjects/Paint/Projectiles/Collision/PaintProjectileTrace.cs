using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    internal static class PaintProjectileTrace
    {
        public static bool HitEnemy(IReadOnlyDictionary<int2, TerritoryOwner> colors, TerritoryOwner own,
            float2 start, float2 end, out int2 cell, out float fraction, bool includeNeutral = false)
        {
            var movement = end - start;
            cell = CellCoordinates.FromPosition(start);
            // Endpoints on grid lines need the direction-aware boundary rules below.
            if (math.all(end > (float2)cell & end < (float2)cell + 1))
            {
                fraction = 0;
                return colors.TryGetValue(cell, out var owner) && owner != own &&
                    (includeNeutral || owner != TerritoryOwner.Neutral);
            }

            var step = (int2)math.sign(movement);
            cell -= math.select(new int2(0), new int2(1), (step < 0) & (start == (float2)cell));
            var boundary = (float2)cell + math.select(new float2(0), new float2(1), step > 0);
            var next = math.select(new float2(float.PositiveInfinity), (boundary - start) / movement, step != 0);
            var stride = math.abs(1 / movement);
            fraction = 0;

            while (true)
            {
                if (colors.TryGetValue(cell, out var color) && color != own && (includeNeutral || color != TerritoryOwner.Neutral))
                    return true;

                fraction = math.cmin(next);
                if (fraction > 1) return false;
                var crossed = next == fraction;
                cell += math.select(new int2(0), step, crossed);
                next += math.select(new float2(0), stride, crossed);
            }
        }
    }
}
