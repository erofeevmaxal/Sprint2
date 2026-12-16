using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Robots.Shooting
{
    [DisableAutoCreation]
    public partial class TurtleShieldSystem : SystemBase
    {
        private PaintTerritory territory;
        private EntityQuery cells;

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            cells = GetEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            territory = new PaintTerritory(EntityManager);
        }

        protected override void OnUpdate()
        {
            if (!SystemAPI.GetSingleton<MatchState>().Running) return;

            bool refreshed = false;
            foreach (var (attack, affiliation, pose) in SystemAPI.Query<RefRO<RobotAttack>,
                         RefRO<ColorAffiliation>, RefRO<LocalTransform>>())
            {
                if (attack.ValueRO.ShieldUntil <= SystemAPI.Time.ElapsedTime) continue;
                if (!refreshed) territory.Refresh(cells);
                refreshed = true;

                float radius = attack.ValueRO.ShieldRadius;
                var position = pose.ValueRO.Position.xy;
                var owner = affiliation.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                int2 center = CellCoordinates.FromPosition(position);
                int reach = (int)math.ceil(radius);
                for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    var cell = center + new int2(x, y);
                    if (math.distancesq(position, CellCoordinates.Center(cell)) <= radius * radius &&
                        territory.CanPaint(cell, owner)) territory.Apply(cell, owner);
                }
            }
        }
    }
}
