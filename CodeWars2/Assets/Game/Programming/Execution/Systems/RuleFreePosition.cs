using Sprint2.Match;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private NavMeshPath probePath;

        private static bool AtDistance(float2 position, float2 center, float distance) =>
            math.abs(math.distance(position, center) - distance) <= 0.22f;

        private bool ReservePlace(Entity entity, Entity robot, float2 origin, float2 center, float distance, Entity target)
        {
            var deployment = World.GetExistingSystemManaged<DeploymentSystem>();
            if (!NavMesh.SamplePosition(new Vector3(origin.x, 0, origin.y), out var from, .8f, NavMesh.AllAreas))
                return false;
            probePath ??= new NavMeshPath();
            var clearance = deployment.ReadObstacles(robot);
            float radius = deployment.Radius(robot);
            foreach (var (intent, executor) in SystemAPI.Query<RefRO<NavigateIntent>, RefRO<ProgramExecutor>>())
                if (intent.ValueRO.Reserved && executor.ValueRO.Robot != robot)
                    clearance.AddRobot(intent.ValueRO.Point, deployment.Radius(executor.ValueRO.Robot));

            // Search alternately to the left and right of the nearest point on the ring.
            float start = math.atan2(origin.y - center.y, origin.x - center.x);
            int count = math.max(24, (int)math.ceil(2 * math.PI * distance / 0.5f));
            for (int i = 0; i < count; i++)
            {
                int step = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                float angle = start + step * 2 * math.PI / count;
                var point = center + distance * new float2(math.cos(angle), math.sin(angle));
                // Bake height is not part of the XY distance to the marker.
                if (!NavMesh.SamplePosition(new Vector3(point.x, 0, point.y), out var hit, .15f, NavMesh.AllAreas))
                    continue;
                point = new float2(hit.position.x, hit.position.z);
                if (math.abs(math.distance(point, center) - distance) > .06f ||
                    clearance.Check(point, radius + 0.08f) != PlacementCellStatus.Open) continue;
                if (!NavMesh.CalculatePath(from.position, hit.position, NavMesh.AllAreas, probePath) ||
                    probePath.status != NavMeshPathStatus.PathComplete) continue;

                EntityManager.SetComponentData(entity, new NavigateIntent
                {
                    Reserved = true, FixedPoint = true, Point = point, Anchor = center, Target = target,
                    AvoidObstacles = true, StopDistance = CellNavigationTarget.StopDistance
                });
                EntityManager.SetComponentEnabled<NavigateIntent>(entity, true);
                return true;
            }
            return false;
        }

        private void TrackPlace(ProgramExecution execution, Entity entity, Entity robot)
        {
            var intent = EntityManager.GetComponentData<NavigateIntent>(entity);
            var action = execution.Destination;
            float2 center = intent.Anchor;
            if (intent.Target != Entity.Null)
            {
                if (!EntityManager.HasComponent<Unity.Transforms.LocalTransform>(intent.Target))
                {
                    CancelIntent(execution, entity, robot);
                    return;
                }
                center = Position(intent.Target);
            }
            else if (action.Block.Target == RuleTarget.Point)
                center = action.Book.Find(action.Block.Point).Position;

            if (AtDistance(Position(robot), center, action.Block.Amount))
            {
                CancelIntent(execution, entity, robot);
                return;
            }
            if (SystemAPI.Time.ElapsedTime < execution.NextPlaceSearch) return;
            execution.NextPlaceSearch = SystemAPI.Time.ElapsedTime + 0.35;
            var deployment = World.GetExistingSystemManaged<DeploymentSystem>();
            if (AtDistance(intent.Point, center, action.Block.Amount) &&
                deployment.ReadObstacles(robot).Check(intent.Point, deployment.Radius(robot)) == PlacementCellStatus.Open)
                return;

            CancelIntent(execution, entity, robot);
            if (!ReservePlace(entity, robot, Position(robot), center, action.Block.Amount, intent.Target)) return;
            execution.Destination = action;
            Request(execution, entity);
        }
    }
}
