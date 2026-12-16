using Sprint2.Robots.Shooting;
using Sprint2.Programming.Execution;
using Sprint2.Robots.Navigation;
using Sprint2.Programming.Model.Commands;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots
{
    [DisableAutoCreation]
    public partial class RobotActionResultSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            foreach (var (executor, progressRef, entity) in SystemAPI.Query<RefRO<ProgramExecutor>, RefRW<ActionProgress>>().WithEntityAccess())
            {
                var progress = progressRef.ValueRO;
                if (progress.Status != ActionStatus.Running) continue;
                if (EntityManager.IsComponentEnabled<NavigateIntent>(entity)) continue;

                Entity robot = executor.ValueRO.Robot;
                if (RobotAttack.IsStunned(EntityManager, robot, SystemAPI.Time.ElapsedTime)) continue;
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                progress.Elapsed += dt;
                bool completed;
                if (EntityManager.IsComponentEnabled<MoveIntent>(entity))
                {
                    var move = EntityManager.GetComponentData<MoveIntent>(entity);
                    progress.Travelled += math.distance(pose.Position.xy, progress.LastPosition.xy);
                    progress.LastPosition = pose.Position;
                    completed = move.Limit switch
                    {
                        MoveLimit.WhileCondition => false,
                        MoveLimit.Seconds => progress.Elapsed + 0.00001f >= progress.Duration,
                        MoveLimit.UntilCollision => progress.Collided,
                        MoveLimit.Distance => progress.Travelled + 0.001f >= move.Amount,
                        _ => progress.Collided || progress.Travelled + 0.001f >= move.Amount
                    };

                    // If contact slowed a timed profile before the distance was reached,
                    // continue at low speed rather than leaving an unfinished zero-speed action.
                    if (!completed && (move.Limit == MoveLimit.DistanceOrCollision || move.Limit == MoveLimit.Distance) &&
                        progress.Elapsed >= progress.Duration)
                    {
                        float remaining = move.Amount - progress.Travelled;
                        SpeedProfile.Configure(ref progress, EntityManager.GetComponentData<RobotMotion>(robot), remaining, false);
                        progress.Elapsed = 0;
                    }
                }
                else
                {
                    float angle = TurnIntentSystem.Angle(pose.Rotation);
                    float delta = angle - progress.LastAngle;
                    progress.Travelled += math.abs(math.atan2(math.sin(delta), math.cos(delta)));
                    progress.LastAngle = angle;
                    float target = math.abs(math.radians(EntityManager.GetComponentData<TurnIntent>(entity).Degrees));
                    completed = progress.Travelled + 0.0001f >= target;
                }

                if (completed)
                {
                    EntityManager.SetComponentData(robot, new PhysicsVelocity());
                    progress.Status = ActionStatus.Completed;
                }
                progressRef.ValueRW = progress;
            }
        }
    }
}
