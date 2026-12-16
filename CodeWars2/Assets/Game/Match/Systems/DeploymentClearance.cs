using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    internal sealed class DeploymentClearance
    {
        internal const float DefaultRadius = 1.1f;
        private readonly List<(float2 Center, float Radius)> robots = new();
        private readonly List<(Aabb Bounds, RigidBody Body)> obstacles = new();

        internal void Clear()
        {
            robots.Clear();
            obstacles.Clear();
        }

        internal void AddRobot(float2 center, float radius) => robots.Add((center, radius));

        internal void AddObstacle(LocalTransform pose, PhysicsCollider collider)
        {
            var body = new RigidBody
            {
                Collider = collider.Value,
                WorldFromBody = new RigidTransform(pose.Rotation, pose.Position),
                Scale = pose.Scale
            };
            var bounds = body.CalculateAabb();
            obstacles.Add((bounds, body));
        }

        internal PlacementCellStatus Check(float2 center, float radius = DefaultRadius)
        {
            var input = new PointDistanceInput
            {
                Position = new float3(center, 0), MaxDistance = radius, Filter = CollisionFilter.Default
            };
            foreach (var obstacle in obstacles)
            {
                var bounds = obstacle.Bounds;
                bounds.Expand(radius);
                if (bounds.Contains(input.Position) && obstacle.Body.CalculateDistance(input))
                    return PlacementCellStatus.Blocked;
            }

            foreach (var robot in robots)
                if (math.distancesq(robot.Center, center) < (radius + robot.Radius) * (radius + robot.Radius))
                    return PlacementCellStatus.Occupied;

            return PlacementCellStatus.Open;
        }
    }
}
