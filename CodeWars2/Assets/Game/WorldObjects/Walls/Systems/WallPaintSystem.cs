using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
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
        private readonly HashSet<int2> previousCells = new();
        private readonly HashSet<int2> covered = new();
        private EntityQuery cells;
        private PaintTerritory territory;
        private int round;

        protected override void OnCreate()
        {
            cells = GetEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            territory = new PaintTerritory(EntityManager);
        }

        protected override void OnUpdate()
        {
            if (SystemAPI.TryGetSingleton<MatchState>(out var match) && match.RoundNumber != round)
            {
                round = match.RoundNumber;
                previousPoses.Clear();
            }

            bool countTrainingCells = SystemAPI.TryGetSingleton<TrainingArena>(out var arena) &&
                Training.TrainingSession.Stage == Training.TrainingStage.PushWall && arena.Pusher != Entity.Null &&
                EntityManager.Exists(arena.Pusher) &&
                EntityManager.GetComponentData<Programming.Execution.ProgramExecutor>(arena.Pusher).ProgramSlot >= 0;
            PaintTerritory field = null;
            foreach (var (paint, shape, triangles, transform, entity) in SystemAPI.Query<
                         RefRO<WallPaint>, DynamicBuffer<WallShapeTriangle>,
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

                var charge = paint.ValueRO;
                if (charge.Color == AffiliationColor.Neutral) continue;

                var previousTransform = previous.ToMatrix();
                previousCells.Clear();
                foreach (var triangle in shape)
                    CollectCells(previousCells, new ArenaWallTriangle
                    {
                        A = math.transform(previousTransform, new float3(triangle.A, 0)).xy,
                        B = math.transform(previousTransform, new float3(triangle.B, 0)).xy,
                        C = math.transform(previousTransform, new float3(triangle.C, 0)).xy
                    });

                covered.Clear();
                foreach (var triangle in triangles)
                    CollectCells(covered, triangle);

                covered.ExceptWith(previousCells);
                if (covered.Count == 0) continue;

                if (field == null)
                {
                    territory.Refresh(cells);
                    field = territory;
                }
                var color = charge.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                foreach (var coordinate in covered)
                {
                    if (!field.CanPaint(coordinate, color)) continue;

                    field.Apply(coordinate, color);
                    if (countTrainingCells && entity == arena.Wall && color == TerritoryOwner.Blue) arena.PaintedCells++;
                }
            }
            if (countTrainingCells) SystemAPI.SetSingleton(arena);
        }

        private static void CollectCells(HashSet<int2> cells, ArenaWallTriangle triangle)
        {
            var minimum = CellCoordinates.FromPosition(math.min(triangle.A, math.min(triangle.B, triangle.C)));
            var maximum = CellCoordinates.FromPosition(math.max(triangle.A, math.max(triangle.B, triangle.C)));
            for (int y = minimum.y; y <= maximum.y; y++)
            for (int x = minimum.x; x <= maximum.x; x++)
            {
                var coordinate = new int2(x, y);
                if (ArenaFieldGeometry.OverlapsCell(triangle, coordinate)) cells.Add(coordinate);
            }
        }
    }
}
