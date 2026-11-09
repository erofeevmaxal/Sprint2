using Sprint2.Arena.Cells;
using Sprint2.Arena.Zones;
using Sprint2.WorldObjects.Paint;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Cannon
{
    internal static class CannonPaintTrace
    {
        public static bool Hit(PaintTerritory territory, in CannonShot shot, float2 start, float2 end,
            bool solidImpact, out int2? paintCell, out float2 impact)
        {
            // Walk every crossed cell in order so a fast or diagonal shot cannot skip paint.
            var movement = end - start;
            var cell = CellCoordinates.FromPosition(start);
            var step = (int2)math.sign(movement);
            cell -= math.select(new int2(0), new int2(1), (step < 0) & (start == (float2)cell));
            var boundary = (float2)cell + math.select(new float2(0), new float2(1), step > 0);
            var next = math.select(new float2(float.PositiveInfinity), (boundary - start) / movement, step != 0);
            var stride = math.abs(1 / movement);
            float entry = 0;
            bool previousWasNeutral = false;
            paintCell = null;

            while (true)
            {
                if (!ZoneBounds.Contains(shot.SourceMinimum, CellCoordinates.BuildingSide, cell))
                {
                    if (!territory.Colors.TryGetValue(cell, out var color))
                    {
                        impact = start + movement * entry;
                        return true;
                    }

                    if (!ZoneBounds.Contains(shot.SourceZoneMinimum, shot.SourceZoneSide, cell))
                    {
                        if (previousWasNeutral && color != TerritoryOwner.Neutral)
                        {
                            if (color != shot.Color) paintCell = cell;
                            impact = start + movement * entry;
                            return true;
                        }

                        paintCell = cell;
                        previousWasNeutral = color == TerritoryOwner.Neutral;
                    }
                }

                entry = math.cmin(next);
                // Include a crossing exactly at the end so it cannot be lost between ticks.
                if (entry > 1) break;
                var crossed = next == entry;
                cell += math.select(new int2(0), step, crossed);
                next += math.select(new float2(0), stride, crossed);
            }

            impact = end;
            return solidImpact;
        }
    }
}
