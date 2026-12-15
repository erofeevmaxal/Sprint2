using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private bool LostObject(ProgramExecution execution)
        {
            foreach (var mark in execution.RulesProgram.Objects)
            {
                if (mark.Bound == Entity.Null)
                {
                    var query = GetEntityQuery(ComponentType.ReadOnly<ObjectReferenceId>(), ComponentType.ReadOnly<LocalTransform>());
                    using var objects = query.ToEntityArray(Allocator.Temp);
                    foreach (var item in objects)
                    {
                        if (EntityManager.GetComponentData<ObjectReferenceId>(item).Value != mark.ObjectId) continue;
                        mark.Bound = item;
                        break;
                    }
                }

                // An object ID (for example a deployment slot) may be reused after destruction.
                if (!OnField(mark.Bound, mark.ObjectId)) return true;
            }

            return execution.Received.Data == RuleTarget.SignalObject &&
                !OnField(execution.Received.Object, execution.Received.ObjectId);
        }

        private bool OnField(Entity item, int id) =>
            EntityManager.HasComponent<LocalTransform>(item) && EntityManager.HasComponent<ObjectReferenceId>(item) &&
            EntityManager.GetComponentData<ObjectReferenceId>(item).Value == id;

        private void CancelIntent(ProgramExecution execution, Entity entity, Entity robot)
        {
            execution.Waiting = false;
            execution.Path = null;
            execution.Destination = null;
            EntityManager.SetComponentEnabled<NavigateIntent>(entity, false);
            EntityManager.SetComponentEnabled<TurnIntent>(entity, false);
            EntityManager.SetComponentEnabled<MoveIntent>(entity, false);
            EntityManager.SetComponentData(entity, new ActionProgress());
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
        }

        private void Halt(ProgramExecution execution, Entity entity, Entity robot, double lostAt = double.NegativeInfinity)
        {
            CancelIntent(execution, entity, robot);
            execution.Stopped = true;
            execution.LostAt = lostAt;
            execution.Frames.Clear();
            if (!double.IsNegativeInfinity(lostAt)) Result(execution, false, "Потерял цель");
        }
    }
}
