using Sprint2.Programming.Execution;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;

namespace Sprint2.Robots
{
    [DisableAutoCreation]
    public partial class RobotCollisionSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<SimulationSingleton>();

        protected override void OnUpdate()
        {
            // Finish physics before reading this tick's contacts on the main thread.
            EntityManager.CompleteAllTrackedJobs();
            var simulation = SystemAPI.GetSingleton<SimulationSingleton>().AsSimulation();
            using var contacts = new NativeHashSet<Entity>(128, Allocator.Temp);
            foreach (var collision in simulation.CollisionEvents)
            {
                contacts.Add(collision.EntityA);
                contacts.Add(collision.EntityB);
            }

            foreach (var (executor, progress) in SystemAPI.Query<RefRO<ProgramExecutor>, RefRW<ActionProgress>>().WithAll<MoveIntent>())
                progress.ValueRW.Collided = contacts.Contains(executor.ValueRO.Robot);
        }
    }
}
