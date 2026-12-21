using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private void PushRobot(Entity robot, Entity target, PhysicsVelocity velocity)
        {
            var attack = EntityManager.GetComponentData<RobotAttack>(target);
            float inverseMass = EntityManager.GetComponentData<PhysicsMass>(target).InverseMass;
            velocity.Linear *= math.min(1, inverseMass);
            EntityManager.SetComponentData(target, velocity);

            if (EntityManager.GetComponentData<Robots.RobotIdentity>(target).Player ==
                EntityManager.GetComponentData<Robots.RobotIdentity>(robot).Player) return;

            var source = EntityManager.GetComponentData<RobotAttack>(robot);
            if (attack.StunnedUntil <= SystemAPI.Time.ElapsedTime)
                attack.StunnedUntil = SystemAPI.Time.ElapsedTime + source.StunSeconds;
            attack.FireRequested = false;
            attack.BurstLeft = 0;
            EntityManager.SetComponentData(target, attack);
        }

    }
}
