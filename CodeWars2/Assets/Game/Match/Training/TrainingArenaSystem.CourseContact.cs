using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Training;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        // The button requests a change to the field. Apply it inside the simulation's normal update.
        public bool IntroduceContact(Entity match)
        {
            if (!EntityManager.HasComponent<TrainingArena>(match)) return false;
            var arena = EntityManager.GetComponentData<TrainingArena>(match);
            if (!arena.WaitingForContact || arena.ContactRequested) return false;
            arena.ContactRequested = true;
            EntityManager.SetComponentData(match, arena);
            return true;
        }

        private void PlaceContact(Entity match, ref TrainingArena arena, CourseTask task)
        {
            var start = CellCoordinates.Center(TrainingArena.ShooterCell);
            if (task == CourseTask.Escort)
                arena.Ally = SpawnPracticeRobot(match, 0, start + new float2(4, 0));
            else
                arena.Enemy = SpawnPracticeRobot(match, 1, start + new float2(3, 0));
        }

        private bool AwaitContact(Entity match, ref TrainingArena arena, ref CourseObservation proof,
            CourseTask task, ProgramExecution execution)
        {
            if (EntityManager.Exists(task == CourseTask.Escort ? arena.Ally : arena.Enemy)) return false;
            if (arena.ContactRequested)
            {
                arena.ContactRequested = arena.WaitingForContact = false;
                PlaceContact(match, ref arena, task);
                return true;
            }

            if (arena.WaitingForContact) return true;
            if (proof.RestStarted < 0 && ActiveAction(execution, BlockKind.Stop) &&
                math.lengthsq(EntityManager.GetComponentData<PhysicsVelocity>(arena.Shooter).Linear) < 0.01f)
                proof.RestStarted = SystemAPI.Time.ElapsedTime;
            if (proof.RestStarted >= 0 && SystemAPI.Time.ElapsedTime - proof.RestStarted >= 0.5)
            {
                arena.WaitingForContact = true;
                arena.StageProgress = 1;
            }
            return true;
        }
    }
}
