using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Zones;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects
{
    internal static class BuildingPaintSupply
    {
        public static bool Spend(EntityManager manager, float2 position, AffiliationColor color,
            float cost, ref PaintTerritory field)
        {
            if (color == AffiliationColor.Neutral) return false;
            field ??= new PaintTerritory(manager);
            var minimum = ZoneBounds.Minimum(position, CellCoordinates.BuildingSide);
            var source = PaintConnection.FindAvailableSource(manager, minimum, color,
                field.Colors, cost, CellCoordinates.BuildingSide);
            if (source == Entity.Null) return false;

            var paint = manager.GetComponentData<PaintSource>(source);
            paint.Amount -= cost;
            manager.SetComponentData(source, paint);
            return true;
        }

        public static float2 Forward(quaternion rotation) => math.rotate(rotation, new float3(0, -1, 0)).xy;
    }
}
