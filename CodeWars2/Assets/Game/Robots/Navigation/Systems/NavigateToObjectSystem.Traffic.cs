using System.Collections.Generic;
using Sprint2.Programming.Execution;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    public partial class NavigateToObjectSystem
    {
        private readonly Dictionary<(int Team, int Path, int Vertex), (Entity Robot, float Distance)> leaders = new();
        private readonly List<(Entity Robot, float2 Center, float Radius)> bodies = new();
        private readonly Dictionary<Entity, (int Team, int Path, int Vertex)> requests = new();

        private Entity PrepareTraffic(double now)
        {
            leaders.Clear();
            bodies.Clear();
            requests.Clear();
            Entity next = Entity.Null;
            double oldest = now;
            foreach (var (intent, executor, route) in SystemAPI.Query<RefRO<NavigateIntent>, RefRO<ProgramExecutor>, RobotRoute>())
            {
                var request = intent.ValueRO;
                if (request.PathId == 0) continue;
                var robot = executor.ValueRO.Robot;
                var key = (executor.ValueRO.Player, request.PathId, request.Vertex);
                requests[robot] = key;
                var center = EntityManager.GetComponentData<LocalTransform>(robot).Position.xy;
                var goal = EntityManager.HasComponent<LocalTransform>(request.Target)
                    ? EntityManager.GetComponentData<LocalTransform>(request.Target).Position.xy : request.Point;
                float distance = math.distance(center, goal);
                if (!leaders.TryGetValue(key, out var leader) || distance < leader.Distance ||
                    distance == leader.Distance && robot.Index < leader.Robot.Index)
                    leaders[key] = (robot, distance);

                // Rebuild at most one existing patrol route per tick, oldest deadline first.
                if (request.AvoidObstacles && route.Points.Count > 0 && route.NextRepath < oldest)
                {
                    oldest = route.NextRepath;
                    next = robot;
                }
            }

            if (leaders.Count != 0)
                foreach (var (pose, motion, robot) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<RobotMotion>>()
                             .WithAll<RobotIdentity>().WithEntityAccess())
                    bodies.Add((robot, pose.ValueRO.Position.xy, motion.ValueRO.Radius));
            // A waiting or stunned robot must not monopolize the next turn.
            if (next != Entity.Null)
                EntityManager.GetComponentObject<RobotRoute>(next).NextRepath = now + .3;
            return next;
        }

        private bool WaitingForVertex(Entity robot, int team, NavigateIntent request, float2 position)
        {
            var key = (team, request.PathId, request.Vertex);
            var leader = leaders[key];
            if (robot == leader.Robot) return false;

            float radius = EntityManager.GetComponentData<RobotMotion>(robot).Radius;
            var goal = EntityManager.HasComponent<LocalTransform>(request.Target)
                ? EntityManager.GetComponentData<LocalTransform>(request.Target).Position.xy : request.Point;
            float distance = math.distance(position, goal);
            foreach (var other in bodies)
            {
                if (other.Robot == robot || !requests.TryGetValue(other.Robot, out var otherKey) || key != otherKey)
                    continue;
                float spacing = radius + other.Radius + .35f;
                if (distance <= spacing) return true;
                var ahead = other.Center - position;
                float projection = math.dot(ahead, (goal - position) / distance);
                if (projection <= 0 || projection > spacing + radius * 2 + .5f) continue;
                if (math.lengthsq(ahead) - projection * projection < spacing * spacing &&
                    math.distance(other.Center, goal) < distance) return true;
            }
            return false;
        }

        private void Hold(Entity robot, RobotRoute route, Vector3 position)
        {
            route.Speed = route.StuckFor = 0;
            route.PreviousPosition = position;
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
        }

        private bool SteerAroundRobots(Entity robot, Entity target, float2 center, float radius, ref float3 offset)
        {
            float length = math.length(offset.xy);
            float2 forward = math.normalizesafe(offset.xy);
            float look = math.min(length, radius * 2 + .5f);
            if (ClearLane(robot, target, center, radius, forward * look)) return true;

            // Both sides of a head-on encounter prefer their own right.
            var start = new Vector3(center.x, 0, center.y);
            for (int step = 1; step <= 6; step++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float2 direction = math.mul(float2x2.Rotate(math.radians(15 * step * side)), forward);
                    var probe = direction * math.max(look, radius);
                    if (!ClearLane(robot, target, center, radius, probe)) continue;
                    var end = start + new Vector3(probe.x, 0, probe.y);
                    if (NavMesh.Raycast(start, end, out _, NavMesh.AllAreas)) continue;
                    offset = new float3(direction * length, 0);
                    return true;
                }
            }
            return false;
        }

        private bool ClearLane(Entity robot, Entity target, float2 center, float radius, float2 step)
        {
            foreach (var other in bodies)
            {
                if (other.Robot == robot || other.Robot == target) continue;
                var delta = other.Center - center;
                float projection = math.dot(delta, step);
                if (projection <= 0) continue;
                float gap = radius + other.Radius + .12f;
                float t = math.saturate(projection / math.lengthsq(step));
                if (math.lengthsq(delta - step * t) < gap * gap) return false;
            }
            return true;
        }
    }
}
