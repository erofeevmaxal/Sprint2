using Sprint2.Programming.Model.Commands;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Cannon;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch ControlCannon(CannonCommand command, ProgramExecution execution,
            ObjectProgramContext context, Entity robot)
        {
            var target = context.Resolve(command.Target);
            bool available = EntityManager.HasComponent<CannonLauncher>(target) &&
                BuildingInteraction.IsAvailable(EntityManager, robot, target);
            if (available)
            {
                var cannon = EntityManager.GetComponentData<CannonLauncher>(target);
                cannon.Enabled = command.Enabled;
                if (!command.Enabled)
                {
                    cannon.ShotsLeft = 0;
                    cannon.Delay = 0;
                }
                EntityManager.SetComponentData(target, cannon);
            }

            Result(execution, available, available
                ? command.Enabled ? "Пушка включена" : "Пушка выключена"
                : "Пушка недоступна по расстоянию или объект не является пушкой");
            return Dispatch.Yield;
        }
    }
}
