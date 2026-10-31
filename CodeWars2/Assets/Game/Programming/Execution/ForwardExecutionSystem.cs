using Sprint2.Arena;
using Sprint2.Robots;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    [DisableAutoCreation]
    public partial class ForwardExecutionSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<ArenaSettings>();
        }

        protected override void OnUpdate()
        {
            float cellSize = SystemAPI.GetSingleton<ArenaSettings>().CellSize;

            foreach (var (robotData, motionData, executionData, requestData, instructions) in
                SystemAPI.Query<RefRO<RobotIdentity>, RefRW<RobotMotion>, RefRW<ProgramExecution>,
                    RefRW<ProgramRequest>, DynamicBuffer<ForwardInstruction>>())
            {
                var robot = robotData.ValueRO;
                ref var motion = ref motionData.ValueRW;
                ref var execution = ref executionData.ValueRW;
                ref var request = ref requestData.ValueRW;

                if (request.Reset)
                {
                    motion = new RobotMotion
                    {
                        Position = robot.SpawnPosition,
                        TargetPosition = robot.SpawnPosition,
                        ImpactElapsedTime = RobotMotion.NoImpact
                    };

                    execution = new ProgramExecution();
                    request = new ProgramRequest();
                    continue;
                }

                if (request.Start)
                {
                    execution = new ProgramExecution { Result = ProgramResult.Running };
                    request.Start = false;
                }

                if (execution.Result != ProgramResult.Running || motion.IsMoving)
                    continue;

                if (execution.NextInstructionIndex >= instructions.Length)
                {
                    execution.Result = ProgramResult.Completed;
                    continue;
                }

                motion.TargetPosition = motion.Position + robot.ForwardDirection * cellSize;
                motion.IsMoving = true;
                execution.NextInstructionIndex++;
            }
        }
    }
}
