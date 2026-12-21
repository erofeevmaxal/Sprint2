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
        private readonly List<(Entity Robot, float2 Center, float Radius, int Team)> bodies = new();
        private readonly Dictionary<Entity, (int Team, int Path, int Vertex)> requests = new();
        private readonly Dictionary<Entity, float2> goals = new();

        private Entity PrepareTraffic(double now)
        {
            leaders.Clear();
            bodies.Clear();
            requests.Clear();
            goals.Clear();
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
                goals[robot] = goal;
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
                foreach (var (pose, motion, identity, robot) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<RobotMotion>, RefRO<RobotIdentity>>()
                             .WithEntityAccess())
                    bodies.Add((robot, pose.ValueRO.Position.xy, motion.ValueRO.Radius, identity.ValueRO.Player));
            // A waiting or stunned robot must not monopolize the next turn.
            if (next != Entity.Null)
                EntityManager.GetComponentObject<RobotRoute>(next).NextRepath = now + .3;
            return next;
        }

        private bool AtCrowdedVertex(Entity robot, int team, NavigateIntent request, float2 position, float2 goal)
        {
            if (request.PathId == 0 || !request.FixedPoint || !request.AvoidObstacles) return false;

            float radius = EntityManager.GetComponentData<RobotMotion>(robot).Radius;
            float distance = math.distance(position, goal);

            bool occupied = false;
            bool queued = false;
            foreach (var other in bodies)
            {
                if (other.Robot == robot || other.Team != team) continue;
                bool moving = requests.TryGetValue(other.Robot, out var key);
                if (moving && key.Path != request.PathId) continue;
                float gap = math.distance(other.Center, goal);
                if (gap >= distance) continue;
                if (gap < radius + other.Radius + .35f) occupied = true;
                if (!moving && math.distance(position, other.Center) < radius + other.Radius + .7f &&
                    EntityManager.HasComponent<NavigateIntent>(other.Robot))
                {
                    var last = EntityManager.GetComponentData<NavigateIntent>(other.Robot);
                    if (last.PathId == request.PathId && last.Vertex == request.Vertex &&
                        math.all(last.Point == request.Point)) queued = true;
                }
            }

            // Leave room for another row only when allies have already stopped here.
            if (!occupied || distance > (queued ? 5 : 2.5f) * radius) return false;
            return !NavMesh.Raycast(new Vector3(position.x, 0, position.y),
                new Vector3(goal.x, 0, goal.y), out _, NavMesh.AllAreas);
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

        private bool SteerAroundRobots(Entity robot, Entity target, float2 center, float radius, ref float3 offset, ref float speedLimit)
        {
            float length = math.length(offset.xy);
            float2 forward = math.normalizesafe(offset.xy);
            var start = new Vector3(center.x, 0, center.y);
            var key = requests[robot];
            var desired = forward;
            foreach (var other in bodies)
            {
                if (other.Robot == robot || other.Robot == target) continue;
                float2 delta = other.Center - center;
                float ahead = math.dot(delta, forward);
                if (ahead <= 0 || ahead > radius * 5) continue;
                var right = new float2(forward.y, -forward.x);
                float lateral = math.dot(delta, right);
                float gap = radius + other.Radius + .12f;
                if (math.abs(lateral) >= gap) continue;

                if (requests.TryGetValue(other.Robot, out var theirs) && theirs.Team == key.Team && theirs.Path == key.Path)
                {
                    if (math.dot(goals[other.Robot] - other.Center, forward) >= 0) continue;
                    var axis = math.normalizesafe(goals[robot] - goals[other.Robot], forward);
                    if (math.dot(axis, forward) < .6f) continue;
                    var lane = new float2(axis.y, -axis.x);
                    float shift = radius * 1.2f - math.dot(center - goals[robot], lane);
                    desired = axis + lane * math.clamp(shift / radius, -2f, 2f);
                    break;
                }

                float sign = lateral > .3f * radius ? -1 : 1;
                desired += right * sign * (gap - math.abs(lateral)) / math.max(.2f, ahead - gap);
            }

            // Slide along the edge instead of rejecting an entire diagonal move.
            var direction = math.normalizesafe(desired);
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (var other in bodies)
                {
                    if (other.Robot == robot || other.Robot == target) continue;
                    float2 delta = other.Center - center;
                    float distance = math.length(delta);
                    float gap = distance - radius - other.Radius;
                    if (gap > radius) continue;
                    float2 normal = math.normalizesafe(delta);
                    float limit = math.clamp((gap - .04f) / radius, -.25f, 1);
                    direction -= normal * math.max(0, math.dot(direction, normal) - limit);
                }

                var end = start + new Vector3(direction.x, 0, direction.y) * radius;
                if (!NavMesh.Raycast(start, end, out var hit, NavMesh.AllAreas)) continue;
                var inward = new float2(hit.normal.x, hit.normal.z);
                direction -= inward * math.min(0, math.dot(direction, inward));
            }
            if (math.lengthsq(direction) < .001f) return false;
            speedLimit *= math.min(1, math.length(direction));
            offset = new float3(math.normalizesafe(direction) * length, 0);
            return true;
        }
    }
}
