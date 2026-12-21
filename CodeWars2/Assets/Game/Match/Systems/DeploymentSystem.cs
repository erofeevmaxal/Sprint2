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
        private readonly Queue<(int Player, int Kind, int2 Cell, float ClockwiseDegrees,
            int Program, RobotProgram Snapshot)> deployments = new();
        private readonly Queue<(int Player, Entity Robot, int Program, RobotProgram Snapshot, bool CourseQualified)> assignments = new();

        internal static float DefaultClockwiseDegrees(int player) => player == 0 ? -90f : 90f;

        public void Deploy(int player, int kind, int2 cell) => Deploy(player, kind, cell, DefaultClockwiseDegrees(player));

        public void Deploy(int player, int kind, int2 cell, float clockwiseDegrees,
            int program = -1, RobotProgram snapshot = null) =>
            deployments.Enqueue((player, kind, cell, clockwiseDegrees, program, snapshot));


        public void Assign(int player, Entity robot, int program, string xml)
        {
            if (BlockProgramCompiler.TryCompile(xml, out var snapshot, out _))
                Assign(player, robot, program, snapshot);
        }

        public void Assign(int player, Entity robot, int program, RobotProgram snapshot, bool courseQualified = false) =>
            assignments.Enqueue((player, robot, program, snapshot, courseQualified));

        internal void UpdateAll(int player, int slot, RobotProgram snapshot) =>
            assignments.Enqueue((player, Entity.Null, slot, snapshot, false));

        public void RemoveProgram(int player, int program) =>
            assignments.Enqueue((player, Entity.Null, program, null, false));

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

            ProcessOrders(SystemAPI.GetSingleton<RoundRoster>().ElixirPerSecond * SystemAPI.Time.DeltaTime);
        }

        internal void ProcessOrders(float income)
        {
            var match = SystemAPI.GetSingletonEntity<MatchState>();
            var settings = SystemAPI.GetSingleton<RoundRoster>();
            var players = EntityManager.GetBuffer<PlayerDeployment>(match);
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                player.Elixir = math.min(settings.MaxElixir,
                    player.Elixir + income);
                players[i] = player;
            }

            while (deployments.TryDequeue(out var order))
                Place(match, order.Player, order.Kind, order.Cell, order.ClockwiseDegrees, order.Program, order.Snapshot);
            while (assignments.TryDequeue(out var order))
            {
                if (order.Robot == Entity.Null && order.Snapshot == null) ShiftProgramSlots(order.Player, order.Program);
                else if (order.Robot == Entity.Null)
                {
                    foreach (var executor in SystemAPI.Query<RefRO<ProgramExecutor>>().WithAll<RobotIdentity>())
                        if (executor.ValueRO.NeedsUpdate(order.Player, order.Program, order.Snapshot.Version))
                            Attach(match, order.Player, executor.ValueRO.Robot, order.Program, order.Snapshot, false);
                }
                else Attach(match, order.Player, order.Robot, order.Program, order.Snapshot, order.CourseQualified);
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

        private void Place(Entity match, int player, int kind, int2 coordinate, float clockwiseDegrees,
            int program, RobotProgram snapshot)
        {
            if (player < 0 || player > 1) return;
            bool training = EntityManager.HasComponent<TrainingArena>(match);
            var arena = training ? EntityManager.GetComponentData<TrainingArena>(match) : default;
            if (training && arena.CourseChapter > 0)
            {
                var lesson = Training.TrainingCourse.Get(arena.CourseChapter, arena.CourseExercise);
                if (player != 0 || arena.Shooter != Entity.Null || kind != (int)lesson.Robot ||
                    !coordinate.Equals(TrainingArena.ShooterCell)) return;
            }
            else if (training)
            {
                bool shooter = Training.TrainingSession.Stage == Training.TrainingStage.PlaceRobot &&
                    arena.Shooter == Entity.Null && kind == (int)RobotKind.Common && coordinate.Equals(TrainingArena.ShooterCell);
                bool pusher = Training.TrainingSession.Stage == Training.TrainingStage.PushWall &&
                    arena.Pusher == Entity.Null && kind == (int)RobotKind.Push && coordinate.Equals(TrainingArena.PusherCell);
                if (player != 0 || !(shooter || pusher)) return;
            }
            var roster = EntityManager.GetBuffer<RobotRosterEntry>(match, true);
            if (kind < 0 || kind >= roster.Length) return;
            var entry = roster[kind];
            var players = EntityManager.GetBuffer<PlayerDeployment>(match);
            var deployment = players[player];
            if (entry.Prefab == Entity.Null || deployment.Elixir < entry.Cost) return;

            if (CheckPlacementCell(player, coordinate, entry.Prefab) != PlacementCellStatus.Open) return;
            var center = CellCoordinates.Center(coordinate);

            int slot = deployment.NextSlot++;
            deployment.Elixir -= entry.Cost;
            players[player] = deployment;

            var robot = CreateRobot(entry.Prefab, player, slot, center, clockwiseDegrees);
            if (!training && snapshot != null) Attach(match, player, robot, program, snapshot, false);
            if (!training) return;
            if (arena.CourseChapter > 0 || kind == (int)RobotKind.Common) arena.Shooter = robot;
            else arena.Pusher = robot;
            EntityManager.SetComponentData(match, arena);
        }

        internal Entity CreateRobot(Entity prefab, int player, int slot, float2 center, float clockwiseDegrees)
        {
            var robot = EntityManager.Instantiate(prefab);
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
            return robot;
        }

        private void Attach(Entity match, int player, Entity robot, int program, RobotProgram snapshot, bool courseQualified)
        {
            if (!EntityManager.Exists(robot) || !EntityManager.HasComponent<ProgramExecutor>(robot)) return;
            var executor = EntityManager.GetComponentData<ProgramExecutor>(robot);
            if (executor.Player != player || snapshot == null) return;

            if (EntityManager.HasComponent<CourseObservation>(match))
            {
                var arena = EntityManager.GetComponentData<TrainingArena>(match);
                if (robot != arena.Shooter || arena.ExerciseComplete) return;
                World.GetExistingSystemManaged<TrainingArenaSystem>().StartCourseAttempt(match, ref arena, snapshot, courseQualified);
                EntityManager.SetComponentData(match, arena);
            }
            var execution = EntityManager.GetComponentObject<ProgramExecution>(robot);
            execution.SetProgram(snapshot);
            execution.AssignmentSequence++;
            EntityManager.GetComponentObject<RobotRoute>(robot).Clear();
            EntityManager.SetComponentData(robot, new ActionProgress());
            EntityManager.SetComponentEnabled<MoveIntent>(robot, false);
            EntityManager.SetComponentEnabled<TurnIntent>(robot, false);
            EntityManager.SetComponentEnabled<NavigateIntent>(robot, false);
            EntityManager.SetComponentData(robot, new PhysicsVelocity());

            executor.ProgramSlot = program;
            executor.ProgramVersion = snapshot.Version;
            EntityManager.SetComponentData(robot, executor);
        }
    }
}
