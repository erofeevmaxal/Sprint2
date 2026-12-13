using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        private bool ObserveRangeGate(ref TrainingArena arena, ref CourseObservation proof, ProgramExecution execution)
        {
            if (!arena.CourseProgramQualified) return false;
            if (arena.ContactRequested)
            {
                arena.WaitingForContact = arena.ContactRequested = false;
                // Keep the target on screen and move it using the ordinary program and movement systems.
                var book = new RuleBook();
                var stop = book.Place((Vector2)(CellCoordinates.Center(TrainingArena.ShooterCell) + new float2(2.5f, 0)));
                var approach = book.Add();
                approach.Lines.Add(new RuleLine
                {
                    Test = new RuleBlock(BlockKind.Always),
                    Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Point, Point = stop.Id } }
                });
                EntityManager.GetComponentObject<ProgramExecution>(arena.Enemy).SetProgram(RuleCompiler.Compile(approach, book));
            }
            if (arena.StageProgress == 2) return TargetWasHit(arena);
            if (arena.StageProgress == 1)
            {
                if (!arena.WaitingForContact && Near(PositionOf(arena.Shooter), PositionOf(arena.Enemy), 3))
                    arena.StageProgress = 2;
                return false;
            }
            if (proof.RestStarted < 0 && ActiveAction(execution, BlockKind.Stop))
                proof.RestStarted = SystemAPI.Time.ElapsedTime;
            if (proof.RestStarted >= 0 && SystemAPI.Time.ElapsedTime - proof.RestStarted >= 0.5)
            {
                arena.StageProgress = 1;
                arena.WaitingForContact = true;
            }
            return false;
        }

        private bool ObserveReserveShot(ref TrainingArena arena, ref CourseObservation proof)
        {
            var attack = EntityManager.GetComponentData<RobotAttack>(arena.Shooter);
            if (arena.StageProgress == 0 && attack.Stamina < attack.Cost) arena.StageProgress = 1;
            if (!EntityManager.Exists(arena.Enemy)) return arena.StageProgress == 2;
            var hp = EntityManager.GetComponentData<CombatHealth>(arena.Enemy);
            if (arena.StageProgress == 1 && hp.Current < hp.Maximum &&
                attack.Stamina >= attack.Cost && SystemAPI.Time.ElapsedTime < attack.ReadyAt)
            {
                arena.StageProgress = 2;
                proof.FirstImpactAt = hp.HitAt;
            }
            return arena.StageProgress == 2 && hp.HitAt > proof.FirstImpactAt;
        }

        private bool ObserveFiringPosition(ref TrainingArena arena, ref CourseObservation proof, float2 pose)
        {
            var attack = EntityManager.GetComponentData<RobotAttack>(arena.Shooter);
            if (arena.StageProgress == 0 && !double.IsNegativeInfinity(attack.BlockedAt)) arena.StageProgress = 1;
            if (arena.StageProgress == 1 && arena.HasDestination &&
                Near(arena.Destination, TrainingArena.WaypointA, CourseRules.MarkerTolerance) &&
                Near(pose, arena.Destination, 0.3f) &&
                !EntityManager.GetComponentData<CombatHealth>(arena.Shooter).OnEnemyTerritory) arena.StageProgress = 2;
            if (arena.StageProgress < 2 || attack.ReadyAt <= attack.BlockedAt) return false;
            if (!EntityManager.Exists(arena.Enemy)) return arena.StageProgress == 3;
            var hp = EntityManager.GetComponentData<CombatHealth>(arena.Enemy);
            if (arena.StageProgress == 2 && hp.Current < hp.Maximum)
            {
                proof.FirstImpactAt = hp.HitAt;
                arena.StageProgress = 3;
            }
            return arena.StageProgress == 3 && hp.HitAt > proof.FirstImpactAt;
        }

        private bool TargetWasHit(TrainingArena arena)
        {
            if (!EntityManager.Exists(arena.Enemy)) return true;
            var hp = EntityManager.GetComponentData<CombatHealth>(arena.Enemy);
            return hp.Current < hp.Maximum;
        }
    }
}
