using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots.Navigation
{
    internal static class TargetContactDistance
    {
        internal static bool TryGetApproach(EntityManager manager, Entity robot, Entity target,
            out float3 point, out float gap)
        {
            point = default;
            gap = 0;
            if (!manager.HasComponent<PhysicsCollider>(robot) || !manager.HasComponent<PhysicsCollider>(target))
                return false;

            var robotCollider = manager.GetComponentData<PhysicsCollider>(robot).Value;
            var targetCollider = manager.GetComponentData<PhysicsCollider>(target).Value;
            if (!robotCollider.IsCreated || !targetCollider.IsCreated) return false;

            var robotPose = manager.GetComponentData<LocalTransform>(robot);
            var targetPose = manager.GetComponentData<LocalTransform>(target);
            var body = new RigidBody
            {
                Collider = targetCollider,
                WorldFromBody = new RigidTransform(targetPose.Rotation, targetPose.Position),
                Scale = targetPose.Scale
            };
            var input = new ColliderDistanceInput(robotCollider, float.MaxValue,
                new RigidTransform(robotPose.Rotation, robotPose.Position), robotPose.Scale);

            if (!body.CalculateDistance(input, out DistanceHit hit)) return false;

            gap = hit.Distance;
            point = robotPose.Position - hit.SurfaceNormal * gap;
            point.z = robotPose.Position.z;
            return true;
        }
    }
}
