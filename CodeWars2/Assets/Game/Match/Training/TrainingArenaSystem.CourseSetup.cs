using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        private const float PracticeSeconds = 8;

        private void SetUpExercise(Entity match, ref TrainingArena arena)
        {
            var previous = EntityManager.GetComponentData<MatchState>(match);
            if (previous.Finished)
            {
                previous.Running = true;
                previous.Finished = previous.RedBaseDestroyed = previous.BlueBaseDestroyed = false;
                previous.NextRoundRequested = previous.SurrenderRequested = false;
                EntityManager.SetComponentData(match, previous);
                EntityManager.SetComponentData(match, new RoundResult());
            }
            if (EntityManager.Exists(arena.Shooter)) EntityManager.DestroyEntity(arena.Shooter);
            arena.Shooter = Entity.Null;
            arena.CourseChapter = TrainingSession.Chapter;
            arena.CourseExercise = TrainingSession.Exercise;
            arena.Attempt = 0;
            arena.PriorityMistakeSeen = false;
            var task = TrainingCourse.Get(arena.CourseChapter, arena.CourseExercise).Task;
            var funds = EntityManager.GetBuffer<PlayerDeployment>(match);
            var roster = EntityManager.GetComponentData<RoundRoster>(match);
            float elixir = roster.MaxElixir;
            if (task == CourseTask.TerritoryClock)
            {
                var entries = EntityManager.GetBuffer<RobotRosterEntry>(match, true);
                foreach (var entry in entries)
                    if (entry.Prefab == roster.RobotPrefab)
                    {
                        // Let the player see the card become affordable before the round clock starts.
                        elixir = math.clamp(entry.Cost - 3f * roster.ElixirPerSecond, 0f, roster.MaxElixir);
                        break;
                    }
            }
            funds[0] = new PlayerDeployment { Elixir = elixir };
            var wall = EntityManager.GetComponentData<LocalTransform>(arena.Wall);
            wall.Position.xy = new float2(TrainingArena.WallStart.x, 12);
            EntityManager.SetComponentData(arena.Wall, wall);
            EntityManager.SetComponentData(arena.Wall, new PhysicsVelocity());
            ResetExerciseField(match, ref arena, task);
        }

        internal void StartCourseAttempt(Entity match, ref TrainingArena arena, RobotProgram snapshot, bool qualified)
        {
            var task = TrainingCourse.Get(arena.CourseChapter, arena.CourseExercise).Task;
            ResetExerciseField(match, ref arena, task);
            arena.PriorityExampleRunning = task == CourseTask.Guard && CoursePriorityLab.IsOriginal(snapshot);
            if (arena.PriorityExampleRunning) arena.PriorityMistakeSeen = false;
            // A free-form test run can try its chosen action against a live target immediately.
            if (!qualified && task is (CourseTask.Escort or CourseTask.Retreat)) PlaceContact(match, ref arena, task);
            var home = EntityManager.GetComponentData<RobotHome>(arena.Shooter);
            EntityManager.SetComponentData(arena.Shooter, home.Pose);
            var hp = EntityManager.GetComponentData<CombatHealth>(arena.Shooter);
            var health = CombatHealth.Full(hp.Maximum);
            health.OnEnemyTerritory = task == CourseTask.FiringPosition;
            EntityManager.SetComponentData(arena.Shooter, health);
            var attack = EntityManager.GetComponentData<RobotAttack>(arena.Shooter);
            attack.Stamina = task == CourseTask.ReserveShot ? 0 : attack.MaxStamina;
            attack.BlockedAt = double.NegativeInfinity;
            attack.ReadyAt = 0;
            attack.FireRequested = false;
            EntityManager.SetComponentData(arena.Shooter, attack);
            if (task == CourseTask.TankShield)
            {
                if (!EntityManager.HasComponent<TrainingArmor>(arena.Shooter))
                    EntityManager.AddComponent<TrainingArmor>(arena.Shooter);
                EntityManager.SetComponentData(arena.Shooter, new TrainingArmor());
            }

            if (task is CourseTask.HeavySplash or CourseTask.SprayFan)
            {
                if (!EntityManager.HasComponent<CourseWeaponTrial>(arena.Shooter))
                    EntityManager.AddComponent<CourseWeaponTrial>(arena.Shooter);
                EntityManager.SetComponentData(arena.Shooter, new CourseWeaponTrial());
            }

            arena.Attempt++;
            arena.CourseProgramQualified = qualified;
            arena.TimedAttempt = task == CourseTask.TerritoryClock;
            if (arena.TimedAttempt)
                EntityManager.SetComponentData(match, new RoundClock { Duration = PracticeSeconds, Remaining = PracticeSeconds });
        }

        private void ResetExerciseField(Entity match, ref TrainingArena arena, CourseTask task)
        {
            if (EntityManager.Exists(arena.Ally)) EntityManager.DestroyEntity(arena.Ally);
            if (EntityManager.Exists(arena.Enemy)) EntityManager.DestroyEntity(arena.Enemy);
            EntityManager.DestroyEntity(projectiles);
            arena.Ally = arena.Enemy = Entity.Null;
            arena.ExerciseFailed = arena.ExerciseComplete = arena.HasDestination = arena.TimedAttempt = false;
            arena.CourseProgramQualified = arena.PriorityExampleRunning = false;
            arena.WaitingForContact = arena.ContactRequested = false;
            arena.StageProgress = 0;
            arena.RoleMeasure = 0;
            arena.RoleImpact = default;
            arena.SecondsLeft = PracticeSeconds;
            arena.StageTarget = task switch
            {
                CourseTask.FiringPosition => 4,
                CourseTask.Patrol or CourseTask.PatrolDefense or CourseTask.HeavySplash or
                    CourseTask.TankShield or CourseTask.ReserveShot or CourseTask.RangeGate => 3,
                CourseTask.SprayFan or CourseTask.ScoutAll or CourseTask.Escort or CourseTask.Retreat => 2,
                _ => 1
            };
            var observation = new CourseObservation { RestStarted = -1 };
            var start = CellCoordinates.Center(TrainingArena.ShooterCell);
            if (task is CourseTask.Ram or CourseTask.TankShield)
            {
                observation.EnemyOrigin = start + new float2(task == CourseTask.TankShield ? 8 : 3, 0);
                arena.Enemy = SpawnPracticeRobot(match, 1, observation.EnemyOrigin);
            }
            if (task is CourseTask.RangeGate or CourseTask.ReserveShot or CourseTask.FiringPosition)
            {
                float range = task == CourseTask.ReserveShot ? 5 : 8;
                arena.Enemy = SpawnPracticeRobot(match, 1, start + new float2(range, 0));
            }
            EntityManager.SetComponentData(match, observation);
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                if (cell.ValueRO.Blocked) continue;
                int x = cell.ValueRO.Coordinate.x;
                bool red = task == CourseTask.TankShield ? x >= -3 :
                    task == CourseTask.TerritoryClock ? x >= 0 :
                    task is CourseTask.HeavySplash or CourseTask.SprayFan ? x >= 1 :
                    task is CourseTask.ScoutHome or CourseTask.ScoutEnemy or CourseTask.ScoutAll ? x >= 0 : x >= 12;
                if (task == CourseTask.FiringPosition && arena.Shooter != Entity.Null &&
                    math.abs(cell.ValueRO.Coordinate.y - TrainingArena.ShooterCell.y) <= 1 &&
                    math.abs(x - TrainingArena.ShooterCell.x) <= 1) red = true;
                owner.ValueRW.Value = red ? TerritoryOwner.Red : TerritoryOwner.Blue;
            }
            if (task == CourseTask.TerritoryClock) BalanceTimedField();
        }

        // Start a timed duel level on points while preserving the blue firing lane and enemy tiles ahead.
        private void BalanceTimedField()
        {
            int lead = 0;
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
                if (!cell.ValueRO.Blocked) lead += owner.ValueRO.Value == TerritoryOwner.Blue ? 1 : -1;
            var larger = lead > 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var smaller = lead > 0 ? TerritoryOwner.Red : TerritoryOwner.Blue;
            int difference = math.abs(lead);
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                if (difference == 0) break;
                if (cell.ValueRO.Blocked || math.abs(cell.ValueRO.Coordinate.y) < 5 || owner.ValueRO.Value != larger) continue;
                owner.ValueRW.Value = difference == 1 ? TerritoryOwner.Neutral : smaller;
                difference = math.max(0, difference - 2);
            }
        }

        private Entity SpawnPracticeRobot(Entity match, int player, float2 where)
        {
            var deployment = World.GetExistingSystemManaged<DeploymentSystem>();
            var prefab = EntityManager.GetComponentData<RoundRoster>(match).RobotPrefab;
            return deployment.CreateRobot(prefab, player, 100 + player, where, player == 0 ? -90 : 90);
        }
    }
}
