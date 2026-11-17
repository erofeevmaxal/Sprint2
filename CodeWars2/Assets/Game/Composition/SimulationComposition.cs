using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Equipment;
using Sprint2.WorldObjects.Cannon;
using Sprint2.WorldObjects.Discs;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
using Sprint2.WorldObjects.Capture;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Sprint2.Robots.Navigation;
using Sprint2.Match;
using Sprint2.Presentation.Affiliation;
using Sprint2.Presentation.Equipment;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Physics.Systems;

namespace Sprint2.Composition
{
    public static class SimulationComposition
    {
        public static void InstallLocal(World world)
        {
            Install(world);
            InstallPresentation(world);

            var initialization = world.GetExistingSystemManaged<WorldInitializationGroup>();
            initialization.AddSystemToUpdateList(world.GetOrCreateSystemManaged<LocalMatchSetupSystem>());
            initialization.AddSystemToUpdateList(world.GetOrCreateSystemManaged<CaptureSessionWorldSystem>());
        }

        public static void InstallPresentation(World world)
        {
            var presentation = world.GetOrCreateSystemManaged<PresentationSystemGroup>();
            presentation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<AffiliationSpriteSystem>());
            presentation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<AffiliationMaterialSystem>());
            presentation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ModulePickupVisualSystem>());
            presentation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<CannonPaintCostPopupSystem>());
        }

        public static void Install(World world)
        {
            var initialization = world.GetOrCreateSystemManaged<InitializationSystemGroup>();
            var worldInitialization = world.GetOrCreateSystemManaged<WorldInitializationGroup>();
            worldInitialization.AddSystemToUpdateList(world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>());
            worldInitialization.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ArenaCellOccupancySystem>());
            worldInitialization.AddSystemToUpdateList(world.GetOrCreateSystemManaged<PermanentZoneColorSystem>());
            worldInitialization.AddSystemToUpdateList(world.GetOrCreateSystemManaged<NavigationMeshSystem>());
            initialization.AddSystemToUpdateList(worldInitialization);
            initialization.SortSystems();

            var fixedStep = world.GetOrCreateSystemManaged<FixedStepSimulationSystemGroup>();
            fixedStep.Timestep = 1f / 60;
            var simulation = world.GetOrCreateSystemManaged<RobotSimulationGroup>();
            var actions = world.GetOrCreateSystemManaged<RobotActionsGroup>();
            var physics = world.GetOrCreateSystemManaged<PhysicsSystemGroup>();

            // Move the existing physics loop into our gated group; never add a second one.
            fixedStep.RemoveSystemFromUpdateList(physics);
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<MatchReadinessSystem>());
            simulation.AddSystemToUpdateList(actions);
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<PaintProjectileSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ZoneCellCountSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<BuildingCaptureSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<CannonFireSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<LaserFireSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<DiscFireSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<MortarFireSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<PaintSplashSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RoundClockSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RoundScoreSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<PaintRoundResetSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RestoreSessionWorldSystem>());
            simulation.AddSystemToUpdateList(world.GetOrCreateSystemManaged<NextRoundSystem>());

            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<PaintRefillSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ProgramExecutorSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<MoveIntentSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<TurnIntentSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<NavigateToObjectSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotShootingSystem>());
            actions.AddSystemToUpdateList(physics);
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<WallGeometrySystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<WallPaintSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ModulePickupSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotCollisionSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RobotActionResultSystem>());
            actions.AddSystemToUpdateList(world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>());

            fixedStep.AddSystemToUpdateList(simulation);
            fixedStep.SortSystems();
        }
    }
}
