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
            var match = SystemAPI.GetSingleton<MatchState>();
            if (!match.Running && !match.Finished) return;

            bool finished = match.Finished;
            var matchEntity = SystemAPI.GetSingletonEntity<MatchState>();
            bool clearField = finished && !EntityManager.HasComponent<TrainingArena>(matchEntity)
                && !EntityManager.HasComponent<PracticeRound>(matchEntity);
            var result = SystemAPI.GetSingletonRW<RoundResult>();
            if (result.ValueRO.Counted) return;

            double now = SystemAPI.Time.ElapsedTime;
            if (!finished && result.ValueRO.TotalPoints > 0 && now < result.ValueRO.NextSampleAt) return;

            var snapshot = SystemAPI.GetSingletonBuffer<ScoredCell>();
            if (finished) snapshot.Clear();
            var score = new RoundResult
            {
                Counted = finished,
                NextSampleAt = now + match.ScoreIntervalSeconds,
                BlueBaseDestroyed = match.BlueBaseDestroyed,
                RedBaseDestroyed = match.RedBaseDestroyed
            };

            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                var value = owner.ValueRO.Value;
                if (clearField) owner.ValueRW.Value = TerritoryOwner.Neutral;
                if (cell.ValueRO.Blocked) continue;
                score.TotalPoints++;
                if (value == TerritoryOwner.Blue) score.BlueCells++;
                else if (value == TerritoryOwner.Red) score.RedCells++;

                if (finished && value != TerritoryOwner.Neutral)
                    snapshot.Add(new ScoredCell { Coordinate = cell.ValueRO.Coordinate, Owner = value });
            }

            result.ValueRW = score;
        }
    }
}
