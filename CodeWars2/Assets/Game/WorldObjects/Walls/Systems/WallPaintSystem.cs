using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Walls
{
    [DisableAutoCreation]
    public partial class WallPaintSystem : SystemBase
    {
        private readonly Dictionary<Entity, LocalTransform> previousPoses = new();

        protected override void OnUpdate()
        {
            PaintTerritory field = null;
            var covered = new HashSet<int2>();
            foreach (var (affiliation, triangles, transform, entity) in SystemAPI.Query<RefRO<ColorAffiliation>,
                         DynamicBuffer<ArenaWallTriangle>, RefRO<LocalTransform>>().WithAll<Wall>().WithEntityAccess())
            {
                var pose = transform.ValueRO;
                if (!previousPoses.TryGetValue(entity, out var previous))
                {
                    previousPoses[entity] = pose;
                    continue;
                }
                bool moved = math.distancesq(previous.Position.xy, pose.Position.xy) > 0.000001f ||
                    math.abs(math.dot(previous.Rotation.value, pose.Rotation.value)) < 0.999999f ||
                    previous.Scale != pose.Scale;
                if (!moved) continue;
                previousPoses[entity] = pose;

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
