using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine.AI;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private void SelectLine(ChooseLine program, ProgramExecution execution, Entity robot)
        {
            execution.ConditionTarget = Entity.Null;
            foreach (var (line, body) in program.Lines)
            {
                if (!line.Valid(program.Book) || !Matches(line.Test, program.Book, robot, out var target)) continue;
                execution.ConditionTarget = target;
                execution.Frames.Add(new ExecutionFrame(body, 1));
                return;
            }
        }

        private bool Matches(RuleBlock test, RuleBook book, Entity robot, out Entity target)
        {
            target = Entity.Null;
            switch (test.Kind)
            {
                case BlockKind.Always:
                    return true;
                case BlockKind.AtPoint:
                    return math.distance(Position(robot), (float2)book.Find(test.Point).Position)
                        <= test.Amount + NavigateIntent.ArrivalTolerance;
                case BlockKind.Enemy:
                    target = Nearest(robot, RuleTarget.Enemy, visible: true);
                    return target != Entity.Null;
                case BlockKind.Nearby:
                    target = Nearest(robot, test.Target, test.Amount + NavigateIntent.ArrivalTolerance);
                    return target != Entity.Null;
                default:
                    return false;
            }
        }

        private float2 Position(Entity entity) => EntityManager.GetComponentData<LocalTransform>(entity).Position.xy;

        private Entity Nearest(Entity robot, RuleTarget kind, float radius = float.PositiveInfinity, bool visible = false)
        {
            var origin = Position(robot);
            int player = EntityManager.GetComponentData<RobotIdentity>(robot).Player;
            var query = GetEntityQuery(ComponentType.ReadOnly<RobotIdentity>(), ComponentType.ReadOnly<LocalTransform>());
            using var robots = query.ToEntityArray(Allocator.Temp);
            float best = radius * radius;
            var result = Entity.Null;
            foreach (var item in robots)
            {
                if (item == robot) continue;
                bool ally = EntityManager.GetComponentData<RobotIdentity>(item).Player == player;
                if (ally != (kind == RuleTarget.Ally)) continue;

                var point = Position(item);
                float distance = math.distancesq(origin, point);
                if (distance > best || visible && !ClearView(origin, point)) continue;
                best = distance;
                result = item;
            }
            return result;
        }

        private static bool ClearView(float2 from, float2 to) =>
            NavMesh.SamplePosition(SmoothNavigationPath.ToNav(new float3(from, 0)), out var start, 0.8f, NavMesh.AllAreas)
            && NavMesh.SamplePosition(SmoothNavigationPath.ToNav(new float3(to, 0)), out var end, 0.8f, NavMesh.AllAreas)
            && !NavMesh.Raycast(start.position, end.position, out _, NavMesh.AllAreas);
    }
}
