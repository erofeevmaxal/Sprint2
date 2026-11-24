using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class RoundScoreSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<RoundResult>();
        }

        protected override void OnUpdate()
        {
            bool finished = SystemAPI.GetSingleton<MatchState>().Finished;
            var result = SystemAPI.GetSingletonRW<RoundResult>();
            if (result.ValueRO.Counted) return;

            var snapshot = SystemAPI.GetSingletonBuffer<ScoredCell>();
            if (finished) snapshot.Clear();
            var score = new RoundResult { Counted = finished };

            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                var value = owner.ValueRO.Value;
                if (finished) owner.ValueRW.Value = TerritoryOwner.Neutral;
                if (cell.ValueRO.Blocked) continue;
                score.TotalPoints++;
                if (value == TerritoryOwner.Blue) score.BlueCells++;
                else if (value == TerritoryOwner.Red) score.RedCells++;

                if (finished && value != TerritoryOwner.Neutral)
                    snapshot.Add(new ScoredCell { Coordinate = cell.ValueRO.Coordinate, Owner = value });
            }

            foreach (var (paint, affiliation) in SystemAPI.Query<RefRO<WallPaint>, RefRO<ColorAffiliation>>().WithAll<Wall>())
            {
                int capacity = paint.ValueRO.Capacity;
                score.TotalPoints += capacity;
                if (affiliation.ValueRO.Color == AffiliationColor.Blue) score.BlueFigurePaint += capacity;
                else if (affiliation.ValueRO.Color == AffiliationColor.Red) score.RedFigurePaint += capacity;
            }

            result.ValueRW = score;
        }
    }
}
