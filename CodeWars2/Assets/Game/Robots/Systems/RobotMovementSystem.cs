using Sprint2.Arena;
using Sprint2.Programming.Execution;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Robots
{
    [DisableAutoCreation]
    public partial class RobotMovementSystem : SystemBase
    {
        private const float RenderDepth = -0.2f;
        private const float MinimumMovementDistance = 0.0001f;
        private const float ArrivalDistanceSquared = 0.000001f;

        protected override void OnCreate()
        {
            RequireForUpdate<ArenaSettings>();
        }

        protected override void OnUpdate()
        {
            float deltaTime = SystemAPI.Time.DeltaTime;
            var arena = SystemAPI.GetSingletonEntity<ArenaSettings>();
            var outline = EntityManager.GetBuffer<ArenaOutlinePoint>(arena, true);
            var walls = EntityManager.GetBuffer<ArenaWall>(arena, true);

            foreach (var (robotData, motionData, executionData, transformData) in SystemAPI.Query<RefRO<RobotIdentity>,
                RefRW<RobotMotion>, RefRW<ProgramExecution>, RefRW<LocalTransform>>())
            {
                ref var motion = ref motionData.ValueRW;
                ref var execution = ref executionData.ValueRW;

                UpdateAnimationTimers(ref motion, deltaTime);

                if (motion.IsMoving)
                    MoveRobot(robotData.ValueRO, ref motion, ref execution, outline, walls, deltaTime);

                transformData.ValueRW.Position = new float3(motion.Position, RenderDepth);
            }
        }

        private static void UpdateAnimationTimers(ref RobotMotion motion, float deltaTime)
        {
            motion.AnimationElapsedTime += deltaTime;

            if (motion.ImpactElapsedTime < 0)
                return;

            motion.ImpactElapsedTime += deltaTime;

            if (motion.ImpactElapsedTime >= RobotMotion.ImpactDuration)
                motion.ImpactElapsedTime = RobotMotion.NoImpact;
        }

        private static void MoveRobot(RobotIdentity robot, ref RobotMotion motion, ref ProgramExecution execution,
            DynamicBuffer<ArenaOutlinePoint> outline, DynamicBuffer<ArenaWall> walls, float deltaTime)
        {
            float2 nextPosition = GetNextPosition(motion.Position, motion.TargetPosition, robot.MovementSpeed, deltaTime);

            if (!ArenaClearance.CanOccupy(nextPosition, robot.CollisionRadius, outline, walls))
            {
                motion.IsMoving = false;
                motion.ImpactElapsedTime = 0;
                execution.Result = ProgramResult.WallBlocked;
                return;
            }

            motion.Position = nextPosition;
            motion.IsMoving = math.distancesq(nextPosition, motion.TargetPosition) > ArrivalDistanceSquared;
        }

        private static float2 GetNextPosition(float2 position, float2 target, float speed, float deltaTime)
        {
            float2 direction = target - position;
            float distance = math.length(direction);

            if (distance <= MinimumMovementDistance)
                return target;

            float movementFraction = math.min(1, speed * deltaTime / distance);
            return position + direction * movementFraction;
        }
    }
}
