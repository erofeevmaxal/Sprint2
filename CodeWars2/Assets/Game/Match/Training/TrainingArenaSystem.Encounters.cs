using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        // Stop the completed exercise before introducing the next one, keeping the pupil's draft in the editor.
        private void StopRobot(Entity robot)
        {
            if (!EntityManager.Exists(robot)) return;
            EntityManager.GetComponentObject<ProgramExecution>(robot).SetProgram(null);
            var executor = EntityManager.GetComponentData<ProgramExecutor>(robot);
            executor.ProgramSlot = -1;
            EntityManager.SetComponentData(robot, executor);
            EntityManager.GetComponentObject<RobotRoute>(robot).Clear();
            EntityManager.SetComponentEnabled<MoveIntent>(robot, false);
            EntityManager.SetComponentEnabled<TurnIntent>(robot, false);
            EntityManager.SetComponentEnabled<NavigateIntent>(robot, false);
            EntityManager.SetComponentData(robot, new ActionProgress());
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
            var attack = EntityManager.GetComponentData<RobotAttack>(robot);
            attack.FireRequested = false;
            attack.ReadyAt = SystemAPI.Time.ElapsedTime;
            EntityManager.SetComponentData(robot, attack);
        }

        private void BeginPush(TrainingArena arena)
        {
            StopRobot(arena.Shooter);
            PositionWall(arena.Wall);
        }

        private void BeginRescue(ref TrainingArena arena)
        {
            if (EntityManager.Exists(arena.Pusher)) EntityManager.DestroyEntity(arena.Pusher);
            // Clear the path for the following exercises.
            MoveWallAside(arena.Wall);
            var shooter = EntityManager.GetComponentData<LocalTransform>(arena.Shooter);
            var danger = CellCoordinates.FromPosition(shooter.Position.xy);
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                if (cell.ValueRO.Blocked) continue;
                if (math.all(cell.ValueRO.Coordinate == danger)) owner.ValueRW.Value = TerritoryOwner.Red;
            }
        }

        private void MoveWallAside(Entity wallEntity)
        {
            var wall = EntityManager.GetComponentData<LocalTransform>(wallEntity);
            wall.Position.y += 8;
            EntityManager.SetComponentData(wallEntity, wall);
            EntityManager.SetComponentData(wallEntity, new PhysicsVelocity());
        }

        private void BeginEncounter(Entity match, ref TrainingArena arena)
        {
            StopRobot(arena.Shooter);
            EntityManager.DestroyEntity(projectiles);
            var enemy = PrepareFiringLane(arena, true);
            var deployment = World.GetExistingSystemManaged<DeploymentSystem>();
            var prefab = EntityManager.GetComponentData<RoundRoster>(match).RobotPrefab;
            arena.Enemy = deployment.CreateRobot(prefab, 1, 0, enemy, 90);
            EntityManager.SetComponentData(arena.Enemy, CombatHealth.Full(20));
        }

        private float2 PrepareFiringLane(TrainingArena arena, bool preserveEnemyCell)
        {
            var shooter = EntityManager.GetComponentData<LocalTransform>(arena.Shooter).Position.xy;
            var goal = EntityManager.GetComponentData<LocalTransform>(arena.Base).Position.xy;
            var along = math.normalizesafe(goal - shooter, new float2(1, 0));
            var enemy = shooter + along * 7;
            float goalDistance = math.distance(goal, shooter);
            var enemyCell = CellCoordinates.FromPosition(enemy);
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                if (cell.ValueRO.Blocked) continue;
                var coordinate = cell.ValueRO.Coordinate;
                float2 offset = CellCoordinates.Center(coordinate) - shooter;
                float projection = math.dot(offset, along);
                if (projection >= -1 && projection < goalDistance + 1 &&
                    math.lengthsq(offset - along * projection) < 3)
                    owner.ValueRW.Value = preserveEnemyCell && math.all(coordinate == enemyCell) ? TerritoryOwner.Red : TerritoryOwner.Blue;
            }

            return enemy;
        }
    }
}
