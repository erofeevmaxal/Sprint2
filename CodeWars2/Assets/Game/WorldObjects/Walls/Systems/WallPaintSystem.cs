using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Walls
{
    [DisableAutoCreation]
    public partial class WallPaintSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            PaintTerritory field = null;
            var covered = new HashSet<int2>();
            foreach (var (affiliation, triangles) in SystemAPI.Query<RefRO<ColorAffiliation>,
                         DynamicBuffer<ArenaWallTriangle>>().WithAll<Wall>())
            {
                if (affiliation.ValueRO.Color == AffiliationColor.Neutral) continue;
                field ??= new PaintTerritory(EntityManager);
                var color = affiliation.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                covered.Clear();
                foreach (var triangle in triangles)
                {
                    var minimum = CellCoordinates.FromPosition(math.min(triangle.A, math.min(triangle.B, triangle.C)));
                    var maximum = CellCoordinates.FromPosition(math.max(triangle.A, math.max(triangle.B, triangle.C)));
                    for (int y = minimum.y; y <= maximum.y; y++)
                    for (int x = minimum.x; x <= maximum.x; x++)
                    {
                        var coordinate = new int2(x, y);
                        if (ArenaFieldGeometry.OverlapsCell(triangle, coordinate)) covered.Add(coordinate);
                    }
                }

                foreach (var coordinate in covered)
                    if (field.CanPaint(coordinate, color)) field.Apply(coordinate, color);
            }
        }
    }
}
