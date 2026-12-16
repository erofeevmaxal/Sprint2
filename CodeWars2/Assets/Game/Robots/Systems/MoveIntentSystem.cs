using Sprint2.Robots.Shooting;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots
{
    [DisableAutoCreation]
    public partial class MoveIntentSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            foreach (var (request, executor, state) in SystemAPI.Query<RefRO<MoveIntent>, RefRO<ProgramExecutor>, RefRW<ActionProgress>>())
            {
                Entity robot = executor.ValueRO.Robot;
                if (RobotAttack.IsStunned(EntityManager, robot, SystemAPI.Time.ElapsedTime)) continue;
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                var progress = state.ValueRO;
                if (progress.Status == ActionStatus.Requested)
                {
                    progress.Status = ActionStatus.Running;
                    progress.LastPosition = pose.Position;
                    bool continuous = request.ValueRO.Limit == MoveLimit.WhileCondition;
                    SpeedProfile.Configure(ref progress, EntityManager.GetComponentData<RobotMotion>(robot),
                        continuous ? float.PositiveInfinity : request.ValueRO.Amount,
                        continuous || request.ValueRO.Limit == MoveLimit.Seconds);
                }

                float distance = request.ValueRO.Limit == MoveLimit.UntilCollision
                    ? EntityManager.GetComponentData<RobotMotion>(robot).Speed * dt
                    : SpeedProfile.Distance(progress, progress.Elapsed + dt) - SpeedProfile.Distance(progress, progress.Elapsed);
                if (request.ValueRO.Limit == MoveLimit.DistanceOrCollision || request.ValueRO.Limit == MoveLimit.Distance)
                    distance = math.min(distance, math.max(0, request.ValueRO.Amount - progress.Travelled));

                EntityManager.SetComponentData(robot, new PhysicsVelocity
                {
                    Linear = math.rotate(pose.Rotation, new float3(0, -distance / dt, 0))
                });
                state.ValueRW = progress;
            }
        }
    }
}
