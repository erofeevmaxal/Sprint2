using Sprint2.Arena;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch DrivePush(ProgramExecution execution, Entity robot, RobotMotion motion, float elapsed)
        {
            motion.Speed = motion.PushSpeed;
            var profile = new ActionProgress();
            SpeedProfile.Configure(ref profile, motion, motion.PushDistance, false);
            float dt = SystemAPI.Time.DeltaTime;
            float step = SpeedProfile.Distance(profile, elapsed + dt) - SpeedProfile.Distance(profile, elapsed);
            var direction = execution.PushDirection;
            var velocity = new PhysicsVelocity { Linear = new float3(direction * (step / dt), 0) };

            // Drive the touching faces together. The physics solver still limits both bodies at obstacles.
            foreach (var (pose, target) in SystemAPI.Query<RefRO<LocalTransform>>()
                         .WithAny<Wall, PivotGate>().WithEntityAccess())
            {
                if (!TargetContactDistance.TryGetHit(EntityManager, robot, target, 0.01f, out var hit) ||
                    math.dot(direction, hit.SurfaceNormal.xy) >= -0.2f) continue;

                if (EntityManager.HasComponent<PivotGate>(target))
                {
                    var gate = EntityManager.GetComponentData<PivotGate>(target);
                    gate.Push(hit.Position.xy - pose.ValueRO.Position.xy, direction);
                    EntityManager.SetComponentData(target, gate);
                    return FinishPush(execution, robot);
                }

                EntityManager.SetComponentData(target, velocity);
            }

            // Apply the final zero-speed sample to the block as well as the robot.
            if (elapsed >= profile.Duration) return FinishPush(execution, robot);
            EntityManager.SetComponentData(robot, velocity);
            return Dispatch.Retry;
        }

        private Dispatch FinishPush(ProgramExecution execution, Entity robot)
        {
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
            execution.PushStarted = double.NaN;
            Result(execution, true, "Толчок выполнен");
            return Dispatch.Yield;
        }
    }
}
