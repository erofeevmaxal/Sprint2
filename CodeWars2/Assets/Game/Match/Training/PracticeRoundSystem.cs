using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class PracticeRoundSystem : SystemBase
    {
        internal static void Prepare(EntityManager manager, Entity match)
        {
            var clock = manager.GetComponentData<RoundClock>(match);
            clock.Remaining = clock.Duration = math.min(clock.Duration, PracticeRound.TimeLimit);
            clock.Elapsed = 0;
            manager.SetComponentData(match, clock);
            var players = manager.GetBuffer<PlayerDeployment>(match);
            var blue = players[0];
            int price = 0;
            foreach (var card in manager.GetBuffer<RobotRosterEntry>(match, true))
                if (card.Prefab != Entity.Null) price = math.max(price, card.Cost);
            float limit = manager.GetComponentData<RoundRoster>(match).MaxElixir;
            blue.Elixir = math.min(limit, math.max(blue.Elixir, price));
            players[0] = blue;

            manager.AddComponentData(match, new PracticeRound { NextOpponentAt = PracticeRound.FirstOpponentAt });
        }

        protected override void OnCreate() => RequireForUpdate<PracticeRound>();

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingletonEntity<PracticeRound>();
            var practice = EntityManager.GetComponentData<PracticeRound>(match);
            if (practice.ResultRecorded) return;
            ReadRobots(ref practice);
            ReadBases(ref practice);

            var players = EntityManager.GetBuffer<PlayerDeployment>(match, true);
            practice.BlueDeployed = players[0].NextSlot;
            if (players[1].NextSlot != practice.RedDeployed)
            {
                practice.RedDeployed = players[1].NextSlot;
                var clock = EntityManager.GetComponentData<RoundClock>(match);
                practice.NextOpponentAt = clock.Elapsed + PracticeRound.ReinforcementInterval;
            }

            var score = EntityManager.GetComponentData<RoundResult>(match);
            practice.ResultRecorded = score.Counted;
            if (!practice.Started) practice.BlueStartCells = score.BlueCells;
            practice.BluePeakCells = math.max(practice.BluePeakCells, score.BlueCells);
            EntityManager.SetComponentData(match, practice);
        }

        public bool StartMatch(Entity match)
        {
            if (!TrainingSession.Practice || !EntityManager.Exists(match) ||
                !EntityManager.HasComponent<PracticeRound>(match) ||
                !EntityManager.GetComponentData<MatchState>(match).Running) return false;

            var practice = EntityManager.GetComponentData<PracticeRound>(match);
            ReadRobots(ref practice);
            if (!practice.ReadyToStart) return false;
            practice.Started = true;
            practice.BlueStartCells = EntityManager.GetComponentData<RoundResult>(match).BlueCells;
            practice.BluePeakCells = practice.BlueStartCells;
            EntityManager.SetComponentData(match, practice);
            return true;
        }

        private void ReadRobots(ref PracticeRound practice)
        {
            practice.BlueAlive = practice.RedAlive = practice.BlueProgrammed = 0;
            practice.BlueAwaitingProgram = practice.BlueInDanger = practice.LiveRed = Entity.Null;
            float lowestHealth = float.PositiveInfinity;
            foreach (var (identity, execution, health, robot) in SystemAPI
                         .Query<RefRO<RobotIdentity>, ProgramExecution, RefRO<CombatHealth>>().WithEntityAccess())
            {
                if (health.ValueRO.Current <= 0) continue;
                if (identity.ValueRO.Player != 0)
                {
                    practice.RedAlive++;
                    if (practice.LiveRed == Entity.Null) practice.LiveRed = robot;
                    continue;
                }

                practice.BlueAlive++;
                if (execution.RulesProgram?.Lines.Count > 0) practice.BlueProgrammed++;
                else if (practice.BlueAwaitingProgram == Entity.Null) practice.BlueAwaitingProgram = robot;
                if (health.ValueRO.OnEnemyTerritory && health.ValueRO.Current < lowestHealth &&
                    EntityManager.HasComponent<RobotAttack>(robot) &&
                    EntityManager.GetComponentData<RobotAttack>(robot).Kind != RobotRoles.Turtle)
                {
                    lowestHealth = health.ValueRO.Current;
                    practice.BlueInDanger = robot;
                }
            }
            practice.BlueOnEnemyPaint = practice.BlueInDanger != Entity.Null;
        }

        private void ReadBases(ref PracticeRound practice)
        {
            practice.BlueBase = practice.RedBase = Entity.Null;
            practice.BlueBaseHealth = practice.RedBaseHealth = 0;
            foreach (var (team, health, entity) in SystemAPI.Query<RefRO<ColorAffiliation>, RefRO<CombatHealth>>()
                         .WithAll<StartingTerritory>().WithEntityAccess())
            {
                float fraction = health.ValueRO.Maximum > 0 ? math.saturate(health.ValueRO.Current / health.ValueRO.Maximum) : 0;
                if (team.ValueRO.Color == AffiliationColor.Blue)
                {
                    practice.BlueBaseHealth = fraction;
                    if (health.ValueRO.Current > 0) practice.BlueBase = entity;
                }
                else if (team.ValueRO.Color == AffiliationColor.Red)
                {
                    practice.RedBaseHealth = fraction;
                    if (health.ValueRO.Current > 0) practice.RedBase = entity;
                }
            }
        }
    }
}
