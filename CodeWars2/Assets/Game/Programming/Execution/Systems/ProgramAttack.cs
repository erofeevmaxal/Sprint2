using Sprint2.Robots;
using Sprint2.WorldObjects.Combat;
using Sprint2.Robots.Shooting;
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
            bool dash = attack.Kind == RobotKind.Push ||
                attack.Kind == (attack.Legacy ? RobotKind.Tank : RobotRoles.Ram);
            var motion = EntityManager.GetComponentData<RobotMotion>(robot);
            if (dash && !double.IsNaN(execution.PushStarted))
                return PushForward(execution, robot, motion, now, attack.Kind);

            if (attack.Legacy && !dash && EntityManager.GetComponentData<CombatHealth>(robot).OnEnemyTerritory)
            {
                attack.BlockedAt = now;
                EntityManager.SetComponentData(robot, attack);
                Result(execution, false, "Нельзя стрелять на чужой территории");
                return Dispatch.Yield;
            }
            if (now < attack.ReadyAt || !attack.HasEnoughPaint) return Dispatch.Retry;

            attack.Paint = math.max(0, attack.Paint - attack.Cost);
            attack.ReadyAt = now + attack.Cooldown;
            // A full magazine gives a fixed number of consecutive attacks. Empty starts refilling immediately.
            attack.RechargeAt = attack.Legacy || attack.Paint < attack.Cost ? now : attack.ReadyAt;
            if (attack.ShieldSeconds > 0) attack.ShieldUntil = now + attack.ShieldSeconds;
            attack.FireRequested = !dash;
            EntityManager.SetComponentData(robot, attack);
            if (dash)
            {
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                execution.PushDirection = direction ?? math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
                execution.PushedBlocks.Clear();
                execution.PushStarted = now;
                return PushForward(execution, robot, motion, now, attack.Kind);
            }

            Result(execution, true, "Атака выполнена");
            return Dispatch.Yield;
        }
    }
}
