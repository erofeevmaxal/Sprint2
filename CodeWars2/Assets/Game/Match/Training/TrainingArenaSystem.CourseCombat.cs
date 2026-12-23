using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        private bool AttackFinished(CourseTask task, in TrainingArena arena) => task switch
        {
            CourseTask.Turn or CourseTask.ScoutAll or CourseTask.RangeGate or CourseTask.ReserveShot or
                CourseTask.FiringPosition => FinishVolley(arena.Shooter, arena.Enemy),
            CourseTask.HeavySplash => FinishVolley(arena.Shooter, arena.Ally),
            CourseTask.ScoutEnemy or CourseTask.SprayFan => FinishVolley(arena.Shooter, Entity.Null),
            _ => true
        };

        // Stop the next attack, but let the shooting system fire the rest of this burst.
        // On a miss, the projectile is no longer relevant once it has passed the target.
        private bool FinishVolley(Entity shooter, Entity target)
        {
            EntityManager.GetComponentObject<ProgramExecution>(shooter).Stopped = true;
            var attack = EntityManager.GetComponentData<RobotAttack>(shooter);
            if (attack.FireRequested || attack.BurstLeft > 0) return false;

            bool ground = target == Entity.Null;
            if (!ground && !EntityManager.Exists(target)) return true;
            float2 aim = ground ? default : PositionOf(target);
            foreach (var (projectile, pose) in SystemAPI.Query<RefRO<PaintProjectile>, RefRO<LocalTransform>>())
            {
                var shot = projectile.ValueRO;
                if (shot.Source != shooter || shot.Bounces > 0) continue;
                if (ground || math.dot(shot.Direction, aim - pose.ValueRO.Position.xy) > 0) return false;
            }
            return true;
        }

        private bool CheckShield(ref TrainingArena arena)
        {
            var attack = EntityManager.GetComponentData<RobotAttack>(arena.Shooter);
            if (attack.ShieldUntil <= SystemAPI.Time.ElapsedTime) return false;
            if (arena.StageProgress < 2)
            {
                arena.StageProgress = 1;
                var edge = TrainingArena.ShooterCell + new int2(0, 3);
                foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
                {
                    if (!cell.ValueRO.Coordinate.Equals(edge) || owner.ValueRO.Value != TerritoryOwner.Blue) continue;
                    arena.StageProgress = 2;
                    FireTrialShot(arena.Enemy);
                    break;
                }
                return false;
            }
            // The dome reverses the shot without changing its owner.
            foreach (var projectile in SystemAPI.Query<RefRO<PaintProjectile>>())
            {
                var shot = projectile.ValueRO;
                if (shot.Source == arena.Enemy && shot.Bounces > 0 && shot.Direction.y > 0) return true;
            }
            return false;
        }

        private bool AwaitTrialShot(ref TrainingArena arena)
        {
            if (!arena.CourseProgramQualified) return true;
            if (arena.StageProgress > 0) return false;
            if (arena.ContactRequested)
            {
                arena.WaitingForContact = arena.ContactRequested = false;
                FireTrialShot(arena.Enemy);
                arena.StageProgress = 1;
            }
            else arena.WaitingForContact = true;
            return true;
        }

        private bool ObserveCounterfire(ref TrainingArena arena)
        {
            if (AwaitTrialShot(ref arena)) return false;
            var shooter = EntityManager.GetComponentData<CombatHealth>(arena.Shooter);
            if (double.IsNegativeInfinity(shooter.HitAt)) return false;
            arena.StageProgress = 2;
            return TargetWasHit(arena);
        }

        private void FireTrialShot(Entity gun)
        {
            // One real attack, with the normal paint cost, then silence while the learner observes.
            var book = new RuleBook();
            var shot = book.Add();
            shot.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward }, new RuleBlock(BlockKind.Stop) }
            });
            EntityManager.GetComponentObject<ProgramExecution>(gun).SetProgram(RuleCompiler.Compile(shot, book));
        }

        private bool ClockLanePainted()
        {
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                var coordinate = cell.ValueRO.Coordinate;
                if (!cell.ValueRO.Blocked && coordinate.x >= 0 && coordinate.y == 0 && owner.ValueRO.Value == TerritoryOwner.Blue)
                    return true;
            }
            return false;
        }
    }
}
