using Sprint2.Presentation.Robots;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Entities;

namespace Sprint2.Composition
{
    public static class ProgrammingSimulationSystems
    {
        public static void Register(World world)
        {
            var simulation = world.GetOrCreateSystemManaged<ProgrammingSimulationGroup>();
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ForwardExecutionSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotMovementSystem>());

            var fixedStep = world.GetOrCreateSystemManaged<FixedStepSimulationSystemGroup>();
            fixedStep.AddSystemToUpdateList(simulation);

            var presentation = world.GetOrCreateSystemManaged<PresentationSystemGroup>();
            presentation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotSpriteSystem>());
        }
    }
}
