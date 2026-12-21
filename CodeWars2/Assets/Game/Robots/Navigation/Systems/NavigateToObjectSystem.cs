using Sprint2.Robots.Shooting;
using Sprint2.Programming.Execution;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Robots.Navigation
{
    [DisableAutoCreation]
    public partial class NavigateToObjectSystem : SystemBase
    {
        // The navigation mesh reserves slightly more space than the physical robot.
        private const float ContactApproachTolerance = 0.5f;

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            var repath = PrepareTraffic(SystemAPI.Time.ElapsedTime);
            foreach (var (intent, executor, progress, route, execution) in
                     SystemAPI.Query<RefRO<NavigateIntent>, RefRO<ProgramExecutor>, RefRW<ActionProgress>, RobotRoute, ProgramExecution>())
            {
                var robot = executor.ValueRO.Robot;
                if (RobotAttack.IsStunned(EntityManager, robot, SystemAPI.Time.ElapsedTime)) continue;
                var request = intent.ValueRO;
                if (!request.FixedPoint && (!EntityManager.Exists(request.Target) ||
                    !EntityManager.HasComponent<LocalTransform>(request.Target) || (request.Chase &&
                    (!EntityManager.HasComponent<ObjectReferenceId>(request.Target) ||
                     EntityManager.GetComponentData<ObjectReferenceId>(request.Target).Value == 0))))
                {
                    Finish(robot, progress, execution, "Объект не найден");
                    continue;
                }
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                Vector3 position = pose.Position;
                Vector3 destination = request.FixedPoint ? new Vector3(request.Point.x, request.Point.y, position.z)
                    : EntityManager.GetComponentData<LocalTransform>(request.Target).Position;
                if (request.Away)
                {
                    var fallback = math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
                    var away = math.normalizesafe(pose.Position.xy - request.Point, fallback);
                    destination = position + new Vector3(away.x, away.y, 0) * 3;
                }
                float stopDistance = request.StopDistance;
                if (request.FixedPoint && request.AvoidObstacles && !request.Away && execution.RulesProgram != null)
                {
                    var approach = CellNavigationTarget.Approach(request.Point, stopDistance);
                    if (math.any(approach != request.Point))
                    {
                        destination = new Vector3(approach.x, approach.y, position.z);
                        stopDistance = CellNavigationTarget.StopDistance;
                    }
                }
                float remaining = Vector2.Distance(position, destination) - stopDistance;
                bool approachContact = false;
                Vector3 targetCenter = destination;
                float contactDistance = 0;
                if (!request.FixedPoint && TargetContactDistance.TryGetApproach(EntityManager, robot, request.Target,
                        out var contactPoint, out float gap))
                {
                    contactDistance = Vector2.Distance(position, destination) - gap;
                    approachContact = request.TouchTarget || stopDistance <= contactDistance;
                    if (approachContact)
                    {
                        destination = contactPoint;
                        stopDistance = 0;
                        remaining = gap;
                    }
                }
                if (remaining <= NavigateIntent.ArrivalTolerance ||
                    AtCrowdedVertex(robot, executor.ValueRO.Player, request, pose.Position.xy, ((float3)destination).xy))
                {
                    Finish(robot, progress, execution, "Прибыл");
                    continue;
                }
                if (request.PathId != 0 && !request.AvoidObstacles &&
                    WaitingForVertex(robot, executor.ValueRO.Player, request, pose.Position.xy))
                {
                    Hold(robot, route, position);
                    continue;
                }

                bool requested = progress.ValueRO.Status == ActionStatus.Requested;
                if (requested)
                {
                    route.Clear();
                    route.PreviousPosition = position;
                    progress.ValueRW.Status = ActionStatus.Running;
                }
                if (request.AvoidObstacles && (route.Points.Count == 0 || robot == repath ||
                    (SystemAPI.Time.ElapsedTime >= route.NextRepath &&
                     (Vector3.Distance(route.Destination, destination) > 0.4f ||
                      (route.Next >= route.Points.Count - 1 && Vector3.Distance(position, route.Points[route.Points.Count - 1]) < 0.2f)))))
                {
                    bool found = SmoothNavigationPath.Build(position, destination, stopDistance, route.Points,
                        approachContact ? ContactApproachTolerance : 0.05f);
                    // The nearest contact point can face a wall. Route around it toward
                    // the object's center, allowing the robot to stop at its surface.
                    if (!found && approachContact)
                        found = SmoothNavigationPath.Build(position, targetCenter, contactDistance, route.Points);
                    if (!found)
                    {
                        Finish(robot, progress, execution, "Путь не найден");
                        continue;
                    }
                    route.Next = 1;
                    route.Destination = destination;
                    route.NextRepath = SystemAPI.Time.ElapsedTime + 0.3;
                }

                Vector3 waypoint = destination;
                if (intent.ValueRO.AvoidObstacles)
                {
                    while (route.Next < route.Points.Count - 1 && Vector3.Distance(position, route.Points[route.Next]) < 0.12f)
                        route.Next++;
                    waypoint = route.Points[Mathf.Min(route.Next, route.Points.Count - 1)];
                    if (approachContact && route.Next >= route.Points.Count - 1 &&
                        Vector2.Distance(position, waypoint) <= ContactApproachTolerance)
                        waypoint = destination;
                }
                var offset = (float3)(waypoint - position);
                offset.z = 0;
                var motion = EntityManager.GetComponentData<RobotMotion>(robot);
                float speedLimit = motion.Speed;
                if (request.PathId != 0 && request.AvoidObstacles &&
                    !SteerAroundRobots(robot, request.Target, pose.Position.xy, motion.Radius, ref offset, ref speedLimit))
                {
                    Hold(robot, route, position);
                    continue;
                }

                float desiredAngle = math.atan2(offset.x, -offset.y);
                float angle = TurnIntentSystem.Angle(pose.Rotation);
                float delta = math.atan2(math.sin(desiredAngle - angle), math.cos(desiredAngle - angle));
                angle += math.clamp(delta, -motion.TurnSpeed * dt, motion.TurnSpeed * dt);
                pose.Rotation = quaternion.RotateZ(angle);
                EntityManager.SetComponentData(robot, pose);

                float alignment = math.max(0, math.cos(delta));
                float desiredSpeed = math.min(motion.Speed, math.min(remaining / dt, math.length(offset) / dt)) * alignment;
                route.Speed = Mathf.MoveTowards(route.Speed, desiredSpeed, motion.Speed / math.max(0.01f, motion.AccelerationTime) * dt);
                EntityManager.SetComponentData(robot, new PhysicsVelocity
                {
                    Linear = math.normalizesafe(offset) * math.min(speedLimit, math.min(route.Speed, math.length(offset) / dt))
                });

                float travelled = Vector3.Distance(position, route.PreviousPosition);
                route.StuckFor = math.min(speedLimit, route.Speed) > 0.2f && travelled < 0.002f ? route.StuckFor + dt : 0;
                route.PreviousPosition = position;
                if (!request.KeepPushing && route.StuckFor > 1)
                    Finish(robot, progress, execution, "Движение заблокировано");
            }
        }

        private void Finish(Entity robot, RefRW<ActionProgress> progress, ProgramExecution execution, string result)
        {
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
            progress.ValueRW.Status = ActionStatus.Completed;
            execution.LastActionResult = result;
            execution.LastActionSucceeded = result == "Прибыл";
        }
    }
}
