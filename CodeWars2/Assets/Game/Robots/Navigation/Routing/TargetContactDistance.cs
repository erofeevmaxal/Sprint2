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
            if (!TryGetHit(manager, robot, target, float.MaxValue, out var hit)) return false;

            var origin = manager.GetComponentData<LocalTransform>(robot).Position;
            gap = hit.Distance;
            point = origin - hit.SurfaceNormal * gap;
            point.z = origin.z;
            return true;
        }

        internal static bool TryGetHit(EntityManager manager, Entity robot, Entity target,
            float maxDistance, out DistanceHit hit)
        {
            hit = default;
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
            var input = new ColliderDistanceInput(robotCollider, maxDistance,
                new RigidTransform(robotPose.Rotation, robotPose.Position), robotPose.Scale);

            return body.CalculateDistance(input, out hit);
        }
    }
}
