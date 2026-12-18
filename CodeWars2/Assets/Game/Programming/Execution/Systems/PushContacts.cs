using Sprint2.Arena;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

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

        private bool StartRebound(Entity robot, Entity block, LocalTransform pose, float2 direction)
        {
            if (!SystemAPI.TryGetSingleton<PhysicsWorldSingleton>(out var physics) ||
                !EntityManager.HasComponent<WallSpring>(block)) return false;

            if (EntityManager.GetComponentData<WallSpring>(block).Pusher != Entity.Null) return true;
            var collider = EntityManager.GetComponentData<PhysicsCollider>(block);
            var input = new ColliderDistanceInput(collider.Value, 0.025f,
                new RigidTransform(pose.Rotation, pose.Position), pose.Scale);

            foreach (var wall in physics.CollisionWorld.Bodies)
            {
                if (!wall.Collider.IsCreated || (!EntityManager.HasComponent<ArenaSurface>(wall.Entity) &&
                    !EntityManager.HasComponent<ArenaDivider>(wall.Entity)) ||
                    !wall.CalculateDistance(input, out var hit) ||
                    math.dot(hit.SurfaceNormal.xy, direction) > -0.5f) continue;

                var attack = EntityManager.GetComponentData<RobotAttack>(robot);
                attack.ReboundUntil = SystemAPI.Time.ElapsedTime + WallSpring.Duration;
                EntityManager.SetComponentData(robot, attack);
                EntityManager.SetComponentData(block, new WallSpring
                {
                    Pusher = robot,
                    Direction = -math.normalize(hit.SurfaceNormal.xy),
                    Distance = attack.SpringDistance,
                    Started = SystemAPI.Time.ElapsedTime,
                    LocalContact = pose.InverseTransformPoint(hit.Position + hit.SurfaceNormal * hit.Distance).xy,
                    RestShape = EntityManager.GetComponentData<PostTransformMatrix>(block).Value
                });
                return true;
            }
            return false;
        }
    }
}
