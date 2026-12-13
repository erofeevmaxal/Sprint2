using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class DeploymentSystem : SystemBase
    {
        private readonly Queue<(int Player, int Kind, int2 Cell, float ClockwiseDegrees)> deployments = new();
        private readonly Queue<(int Player, Entity Robot, int Program, RobotProgram Snapshot)> assignments = new();

        internal static float DefaultClockwiseDegrees(int player) => player == 0 ? -90f : 90f;

        public void Deploy(int player, int kind, int2 cell) => Deploy(player, kind, cell, DefaultClockwiseDegrees(player));

        public void Deploy(int player, int kind, int2 cell, float clockwiseDegrees) =>
            deployments.Enqueue((player, kind, cell, clockwiseDegrees));


        public void Assign(int player, Entity robot, int program, string xml)
        {
            if (BlockProgramCompiler.TryCompile(xml, out var snapshot, out _))
                Assign(player, robot, program, snapshot);
        }

        public void Assign(int player, Entity robot, int program, RobotProgram snapshot) =>
            assignments.Enqueue((player, robot, program, snapshot));

        public void RemoveProgram(int player, int program) =>
            assignments.Enqueue((player, Entity.Null, program, null));

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<RoundRoster>();
        }

        protected override void OnUpdate()
        {
            if (!SystemAPI.GetSingleton<MatchState>().Running)
            {
                deployments.Clear();
                assignments.Clear();
                return;
            }

            var match = SystemAPI.GetSingletonEntity<MatchState>();
            var settings = SystemAPI.GetSingleton<RoundRoster>();
            var players = EntityManager.GetBuffer<PlayerDeployment>(match);
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                player.Elixir = math.min(settings.MaxElixir,
                    player.Elixir + settings.ElixirPerSecond * SystemAPI.Time.DeltaTime);
                players[i] = player;
            }

            while (deployments.TryDequeue(out var order))
                Place(match, order.Player, order.Kind, order.Cell, order.ClockwiseDegrees);
            while (assignments.TryDequeue(out var order))
            {
                if (order.Robot == Entity.Null) ShiftProgramSlots(order.Player, order.Program);
                else Attach(order.Player, order.Robot, order.Program, order.Snapshot);
            }
        }

        private void ShiftProgramSlots(int player, int removed)
        {
            foreach (var executor in SystemAPI.Query<RefRW<ProgramExecutor>>())
            {
                int slot = executor.ValueRO.ProgramSlot;
                if (executor.ValueRO.Player == player && slot >= removed)
                    executor.ValueRW.ProgramSlot = slot == removed ? -1 : slot - 1;
            }
        }

        private void Place(Entity match, int player, int kind, int2 coordinate, float clockwiseDegrees)
        {
            if (player < 0 || player > 1) return;
            var roster = EntityManager.GetBuffer<RobotRosterEntry>(match, true);
            if (kind < 0 || kind >= roster.Length) return;
            var entry = roster[kind];
            var players = EntityManager.GetBuffer<PlayerDeployment>(match);
            var deployment = players[player];
            if (entry.Prefab == Entity.Null || deployment.Elixir < entry.Cost) return;

            var color = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var center = CellCoordinates.Center(coordinate);
            bool valid = false;
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                if (!cell.ValueRO.Coordinate.Equals(coordinate)) continue;
                valid = !cell.ValueRO.Blocked && owner.ValueRO.Value == color;
                break;
            }
            if (!valid || !IsCellClear(center)) return;

            int slot = deployment.NextSlot++;
            deployment.Elixir -= entry.Cost;
            players[player] = deployment;

            var robot = EntityManager.Instantiate(entry.Prefab);
            var transform = EntityManager.GetComponentData<LocalTransform>(robot);
            transform.Position = new float3(center, 0);
            transform.Rotation = quaternion.RotateZ(math.radians(-clockwiseDegrees));
            EntityManager.SetComponentData(robot, transform);
            EntityManager.SetComponentData(robot, new RobotHome { Pose = transform });
            EntityManager.SetComponentData(robot, new RobotIdentity { Player = player, Slot = slot });
            EntityManager.SetComponentData(robot, new ObjectReferenceId { Value = 10000 + player * 1000 + slot });
            EntityManager.SetComponentData(robot, new ColorAffiliation
            {
                Color = player == 0 ? AffiliationColor.Blue : AffiliationColor.Red
            });
            EntityManager.SetComponentData(robot, new ProgramExecutor { Robot = robot, Player = player, ProgramSlot = -1 });
            EntityManager.SetComponentData(robot, new ProgramExecution());
            EntityManager.SetComponentData(robot, new RobotRoute());

            if (SystemAPI.TryGetSingletonRW<ArenaEvents>(out var events))
                events.ValueRW.Deployments++;
        }

        internal const float ClearanceSquared = 2.2f * 2.2f;

        internal bool IsCellClear(float2 center)
        {
            foreach (var pose in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<RobotIdentity>())
                if (math.distancesq(center, pose.ValueRO.Position.xy) < ClearanceSquared) return false;
            return true;
        }

        private void Attach(int player, Entity robot, int program, RobotProgram snapshot)
        {
            if (!EntityManager.Exists(robot) || !EntityManager.HasComponent<ProgramExecutor>(robot)) return;
            var executor = EntityManager.GetComponentData<ProgramExecutor>(robot);
            if (executor.Player != player || snapshot == null) return;

            EntityManager.GetComponentObject<ProgramExecution>(robot).SetProgram(snapshot);
            EntityManager.GetComponentObject<RobotRoute>(robot).Clear();
            EntityManager.SetComponentData(robot, new ActionProgress());
            EntityManager.SetComponentEnabled<MoveIntent>(robot, false);
            EntityManager.SetComponentEnabled<TurnIntent>(robot, false);
            EntityManager.SetComponentEnabled<NavigateIntent>(robot, false);
            EntityManager.SetComponentData(robot, new PhysicsVelocity());

            executor.ProgramSlot = program;
            EntityManager.SetComponentData(robot, executor);
        }
    }
}
