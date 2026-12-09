using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    [DisableAutoCreation]
    public partial class ProgramActionCompletionSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (execution, progress, entity) in SystemAPI.Query<ProgramExecution, RefRW<ActionProgress>>().WithEntityAccess())
            {
                if (progress.ValueRO.Status != ActionStatus.Completed) continue;

                execution.Waiting = false;
                execution.SetActivity(ExecutionActivity.Running);
                progress.ValueRW.Status = ActionStatus.Idle;
                EntityManager.SetComponentEnabled<MoveIntent>(entity, false);
                EntityManager.SetComponentEnabled<TurnIntent>(entity, false);
                EntityManager.SetComponentEnabled<NavigateIntent>(entity, false);
            }
        }
    }
}
