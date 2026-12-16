using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class RedBotSystem : SystemBase
    {
        private const int Player = 1;
        private const int RobotLimit = 4;
        private const double OrderInterval = 1;

        private static readonly RobotKind[] Roster = { RobotKind.Common, RobotKind.Spray, RobotKind.Big };

        private int round;
        private double nextOrderAt;

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<LocalMatchSettings>();
            RequireForUpdate<RoundRoster>();
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (SoloSession.ControlsBothTeams || Training.TrainingSession.Guided || !match.Running ||
                match.Finished || SystemAPI.GetSingleton<LocalMatchSettings>().Player == Player)
                return;

            bool practice = SystemAPI.TryGetSingleton<PracticeRound>(out var lesson);
            double elapsed = practice ? SystemAPI.GetSingleton<RoundClock>().Elapsed : 0;
            if (practice && (!lesson.Started || elapsed < PracticeRound.FirstOpponentAt)) return;

            double now = SystemAPI.Time.ElapsedTime;
            if (round == match.RoundNumber && now < nextOrderAt) return;
            round = match.RoundNumber;
            nextOrderAt = now + OrderInterval;

            if (!TryGetBases(out var home, out var enemy)) return;

            var deployment = World.GetExistingSystemManaged<DeploymentSystem>();
            int robotCount = 0;
            foreach (var (identity, executor, pose, robot) in SystemAPI
                         .Query<RefRO<RobotIdentity>, RefRO<ProgramExecutor>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                if (identity.ValueRO.Player != Player) continue;
                robotCount++;
                if (executor.ValueRO.ProgramSlot >= 0) continue;

                if (practice && identity.ValueRO.Slot == 0)
                {
                    deployment.Assign(Player, robot, 0, PracticeOpponent.Scout());
                    continue;
                }

                var waypoint = FindWaypoint(home, enemy, pose.ValueRO.Position.xy);
                if (practice) deployment.Assign(Player, robot, 0, PracticeOpponent.Support(waypoint, enemy));
                else deployment.Assign(Player, robot, 0, RedBotProgram.Create(waypoint, enemy));
            }

            if (robotCount >= (practice ? PracticeRound.OpponentLimit : RobotLimit)) return;
            if (practice && elapsed < lesson.NextOpponentAt) return;
            var roster = SystemAPI.GetSingletonBuffer<RobotRosterEntry>(true);
            var funds = SystemAPI.GetSingletonBuffer<PlayerDeployment>(true)[Player];
            int kind = (int)Roster[funds.NextSlot % Roster.Length];
            if (kind >= roster.Length || roster[kind].Prefab == Entity.Null)
                kind = (int)RobotKind.Common;
            if (kind >= roster.Length || roster[kind].Prefab == Entity.Null || funds.Elixir < roster[kind].Cost)
                return;

            var rally = practice ? math.lerp(home, enemy, funds.NextSlot == 0 ? 0.2f : 0.4f) : enemy;
            if (TryFindDeploymentCell(deployment, roster[kind].Prefab, rally, out var cell))
                deployment.Deploy(Player, kind, cell);
        }

        private bool TryGetBases(out float2 home, out float2 enemy)
        {
            home = enemy = default;
            bool foundHome = false;
            bool foundEnemy = false;
            foreach (var (territory, team, pose) in SystemAPI
                         .Query<RefRO<StartingTerritory>, RefRO<ColorAffiliation>, RefRO<LocalTransform>>())
            {
                if (!territory.ValueRO.Seeded) continue;
                if (team.ValueRO.Color == AffiliationColor.Red)
                {
                    home = pose.ValueRO.Position.xy;
                    foundHome = true;
                }
                else if (team.ValueRO.Color == AffiliationColor.Blue)
                {
                    enemy = pose.ValueRO.Position.xy;
                    foundEnemy = true;
                }
            }
            return foundHome && foundEnemy;
        }

        private bool TryFindDeploymentCell(DeploymentSystem deployment, Entity prefab, float2 enemy, out int2 coordinate)
        {
            var clearance = deployment.ReadClearance();
            float radius = deployment.Radius(prefab);
            coordinate = default;
            float bestDistance = float.PositiveInfinity;
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                if (cell.ValueRO.Blocked || owner.ValueRO.Value != TerritoryOwner.Red) continue;
                var candidate = CellCoordinates.Center(cell.ValueRO.Coordinate);
                float distance = math.distancesq(candidate, enemy);
                if (distance >= bestDistance ||
                    clearance.CheckPlacement(TerritoryOwner.Red, cell.ValueRO.Coordinate, radius) != PlacementCellStatus.Open)
                    continue;
                coordinate = cell.ValueRO.Coordinate;
                bestDistance = distance;
            }
            return bestDistance < float.PositiveInfinity;
        }

        private float2 FindWaypoint(float2 home, float2 enemy, float2 origin)
        {
            var direction = math.normalizesafe(enemy - home);
            var side = new float2(-direction.y, direction.x);
            var desired = math.lerp(home, enemy, 0.45f) + side * math.dot(origin - home, side);
            var waypoint = origin;
            float bestDistance = math.distancesq(origin, desired);

            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                if (cell.ValueRO.Blocked || owner.ValueRO.Value == TerritoryOwner.Blue) continue;
                var center = CellCoordinates.Center(cell.ValueRO.Coordinate);
                float distance = math.distancesq(center, desired);
                if (distance >= bestDistance) continue;
                waypoint = center;
                bestDistance = distance;
            }
            return waypoint;
        }
    }
}
