using Sprint2.Programming.Execution;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;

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
            // Sphere contacts can push a chassis above the wall or another robot.
            foreach (var (pose, velocity) in SystemAPI.Query<RefRW<LocalTransform>, RefRW<PhysicsVelocity>>()
                         .WithAll<RobotIdentity>())
            {
                pose.ValueRW.Position.z = 0;
                velocity.ValueRW.Linear.z = 0;
            }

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
