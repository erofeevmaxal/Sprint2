using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Entities;
using Unity.Physics.Systems;

namespace Sprint2.Composition
{
    public static class SimulationComposition
    {
        public static void Install(World world)
        {
            var fixedStep = world.GetOrCreateSystemManaged<FixedStepSimulationSystemGroup>();
            fixedStep.Timestep = 1f / 60;
            var simulation = world.GetOrCreateSystemManaged<RobotSimulationGroup>();
            var actions = world.GetOrCreateSystemManaged<RobotActionsGroup>();
            var physics = world.GetOrCreateSystemManaged<PhysicsSystemGroup>();

            // Move the existing physics loop into our gated group; never add a second one.
            fixedStep.RemoveSystemFromUpdateList(physics);
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<MatchReadinessSystem>());
            simulation.AddSystemToUpdateList(actions);
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RoundClockSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RoundScoreSystem>());

            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ProgramExecutorSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<MoveIntentSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<TurnIntentSystem>());
            actions.AddSystemToUpdateList(physics);
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotCollisionSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotActionResultSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>());

            fixedStep.AddSystemToUpdateList(simulation);
            fixedStep.SortSystems();
        }
    }
}
