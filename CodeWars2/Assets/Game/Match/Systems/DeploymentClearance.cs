using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    internal sealed class DeploymentClearance
    {
        private const float RobotRadius = 1.1f;
        private readonly List<float2> robots = new();
        private readonly List<(Aabb Bounds, RigidBody Body)> obstacles = new();

        internal void Clear()
        {
            robots.Clear();
            obstacles.Clear();
        }

        internal void AddRobot(float2 center) => robots.Add(center);

        internal void AddObstacle(LocalTransform pose, PhysicsCollider collider)
        {
            var body = new RigidBody
            {
                Collider = collider.Value,
                WorldFromBody = new RigidTransform(pose.Rotation, pose.Position),
                Scale = pose.Scale
            };
            var bounds = body.CalculateAabb();
            bounds.Expand(RobotRadius);
            obstacles.Add((bounds, body));
        }

        internal PlacementCellStatus Check(float2 center)
        {
            var input = new PointDistanceInput
            {
                Position = new float3(center, 0), MaxDistance = RobotRadius, Filter = CollisionFilter.Default
            };
            foreach (var obstacle in obstacles)
                if (obstacle.Bounds.Contains(input.Position) && obstacle.Body.CalculateDistance(input))
                    return PlacementCellStatus.Blocked;

            foreach (var robot in robots)
                if (math.distancesq(robot, center) < 4 * RobotRadius * RobotRadius)
                    return PlacementCellStatus.Occupied;

            return PlacementCellStatus.Open;
        }
    }
}
