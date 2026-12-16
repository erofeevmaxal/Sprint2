using Sprint2.Robots.Shooting;
using Sprint2.Programming.Execution;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots
{
    [DisableAutoCreation]
    public partial class TurnIntentSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            foreach (var (request, executor, state) in SystemAPI.Query<RefRO<TurnIntent>, RefRO<ProgramExecutor>, RefRW<ActionProgress>>())
            {
                Entity robot = executor.ValueRO.Robot;
                if (RobotAttack.IsStunned(EntityManager, robot, SystemAPI.Time.ElapsedTime)) continue;
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                var progress = state.ValueRO;
                if (progress.Status == ActionStatus.Requested)
                {
                    progress.Status = ActionStatus.Running;
                    progress.LastAngle = Angle(pose.Rotation);
                }

                float remaining = math.max(0, math.abs(math.radians(request.ValueRO.Degrees)) - progress.Travelled);
                float speed = EntityManager.GetComponentData<RobotMotion>(robot).TurnSpeed;
                EntityManager.SetComponentData(robot, new PhysicsVelocity
                {
                    Angular = new float3(0, 0, -math.sign(request.ValueRO.Degrees) * math.min(speed, remaining / dt))
                });
                state.ValueRW = progress;
            }
        }

        internal static float Angle(quaternion rotation)
        {
            float3 right = math.rotate(rotation, new float3(1, 0, 0));
            return math.atan2(right.y, right.x);
        }

        internal static float ClockwiseDegreesTo(quaternion rotation, float2 offset)
        {
            if (math.lengthsq(offset) < 1e-8f) return 0;

            float difference = Angle(rotation) - math.atan2(offset.x, -offset.y);
            return math.degrees(math.atan2(math.sin(difference), math.cos(difference)));
        }
    }
}
