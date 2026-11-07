using Sprint2.Arena.Cells;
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
            if (!SystemAPI.GetSingleton<MatchState>().Finished) return;
            var result = SystemAPI.GetSingletonRW<RoundResult>();
            if (result.ValueRO.Counted) return;

            var snapshot = SystemAPI.GetSingletonBuffer<ScoredCell>();
            snapshot.Clear();
            int blue = 0;
            int red = 0;

            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                if (cell.ValueRO.Blocked) continue;
                var value = owner.ValueRO.Value;
                if (value == TerritoryOwner.Blue) blue++;
                else if (value == TerritoryOwner.Red) red++;

                if (value != TerritoryOwner.Neutral)
                    snapshot.Add(new ScoredCell { Coordinate = cell.ValueRO.Coordinate, Owner = value });

                owner.ValueRW.Value = TerritoryOwner.Neutral;
            }

            result.ValueRW = new RoundResult { Counted = true, BlueCells = blue, RedCells = red };
        }
    }
}
