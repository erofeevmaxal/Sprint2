using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch DriveRam(ProgramExecution execution, Entity robot, RobotMotion motion, float elapsed)
        {
            float remaining = motion.PushDistance - elapsed * motion.PushSpeed;
            if (remaining > 0.0001f)
            {
                float speed = math.min(motion.PushSpeed, remaining / SystemAPI.Time.DeltaTime);
                EntityManager.SetComponentData(robot, new PhysicsVelocity
                {
                    Linear = new float3(execution.PushDirection * speed, 0)
                });
                return Dispatch.Retry;
            }

            EntityManager.SetComponentData(robot, new PhysicsVelocity());
            execution.PushStarted = double.NaN;
            var attack = EntityManager.GetComponentData<RobotAttack>(robot);
            attack.FireRequested = true;
            EntityManager.SetComponentData(robot, attack);
            Result(execution, true, "Рывок и залп");
            return Dispatch.Yield;
        }
    }
}
