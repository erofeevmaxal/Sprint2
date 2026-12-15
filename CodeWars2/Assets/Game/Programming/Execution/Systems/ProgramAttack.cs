using Sprint2.Programming.Model.Commands;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch Attack(ProgramExecution execution, Entity robot, double now, float2? direction = null)
        {
            var attack = EntityManager.GetComponentData<RobotAttack>(robot);
            bool dash = attack.Kind is RobotKind.Tank or RobotKind.Push;
            var motion = EntityManager.GetComponentData<RobotMotion>(robot);
            if (dash && !double.IsNaN(execution.PushStarted))
                return PushForward(execution, robot, motion, now, attack.Kind);

            if (!dash && EntityManager.GetComponentData<CombatHealth>(robot).OnEnemyTerritory)
            {
                attack.BlockedAt = now;
                EntityManager.SetComponentData(robot, attack);
                Result(execution, false, "Нельзя стрелять на чужой территории");
                return Dispatch.Yield;
            }
            if (now < attack.ReadyAt || attack.Stamina + 0.00001f < attack.Cost) return Dispatch.Retry;

            attack.Stamina = math.max(0, attack.Stamina - attack.Cost);
            attack.ReadyAt = now + attack.Cooldown;
            attack.FireRequested = !dash;
            EntityManager.SetComponentData(robot, attack);
            if (dash)
            {
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                execution.PushDirection = direction ?? math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
                execution.PushStarted = now;
                return PushForward(execution, robot, motion, now, attack.Kind);
            }

            Result(execution, true, "Атака выполнена");
            return Dispatch.Yield;
        }
    }
}
