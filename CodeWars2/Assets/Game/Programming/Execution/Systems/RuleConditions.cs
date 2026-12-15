using Sprint2.Arena;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private void SelectLine(ChooseLine program, ProgramExecution execution, Entity robot)
        {
            execution.ActiveLine = FirstMatch(program, robot, out var target, out var signal, out var body);
            execution.ConditionTarget = target;
            // Keep the position at detection time, even if a later command waits before sending it.
            var test = execution.ActiveLine?.Test;
            execution.ConditionPosition = target != Entity.Null && test != null ? Position(target) :
                test?.NeedsPoint == true ? (float2)program.Book.Find(test.Point).Position : default;
            execution.Received = signal;
            if (body != null) execution.Frames.Add(new ExecutionFrame(body, 1));
        }

        private RuleLine FirstMatch(ChooseLine program, Entity robot, out Entity target, out RuleSignal signal,
            out Model.Commands.SequenceCommand sequence)
        {
            target = Entity.Null;
            signal = default;
            foreach (var (line, body) in program.Lines)
            {
                if (!line.Valid(program.Book)) continue;
                if (line.Test.Kind == BlockKind.Signal)
                {
                    if (!Receive(line, robot, out var message)) continue;
                    target = Entity.Null;
                    if (line.Actions.Exists(action => action.UsesSignal)) signal = message;
                }
                else if (!Matches(line.Test, program.Book, robot, out target)) continue;

                sequence = body;
                return line;
            }
            sequence = null;
            return null;
        }

        private bool Matches(RuleBlock test, RuleBook book, Entity robot, out Entity target)
        {
            target = Entity.Null;
            switch (test.Kind)
            {
                case BlockKind.Always:
                    return true;
                case BlockKind.AtPoint:
                    var marker = book.Find(test.Point);
                    if (!marker.IsObject)
                        return CellNavigationTarget.AtMarker(Position(robot), marker.Position, test.Amount);

                    target = marker.Bound;
                    float distance = TargetContactDistance.TryGetApproach(EntityManager, robot, target, out _, out float gap)
                        ? gap : math.distance(Position(robot), Position(target));
                    return distance <= test.Amount + NavigateIntent.ArrivalTolerance;
                case BlockKind.Enemy:
                case BlockKind.Nearby:
                    float range = test.Amount > 0 ? test.Amount : float.PositiveInfinity;
                    if (test.Target != RuleTarget.Point)
                        target = Nearest(robot, test.Target, range, visible: true);
                    else
                    {
                        var point = book.Find(test.Point);
                        target = point.Bound;
                        var from = Position(robot);
                        var to = point.IsObject ? Position(target) : (float2)point.Position;
                        return math.distance(from, to) <= range && VisibleObject(from, to, target);
                    }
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
                if (kind != RuleTarget.Any && ally != (kind == RuleTarget.Ally)) continue;

                var point = Position(item);
                float distance = math.distancesq(origin, point);
                if (distance > best || visible && !VisibleObject(origin, point, item)) continue;
                best = distance;
                result = item;
            }
            return result;
        }

        private bool VisibleObject(float2 from, float2 to, Entity target)
        {
            // Use the physical outline, including rotating gates, up to the nearest face.
            var query = GetEntityQuery(ComponentType.ReadOnly<ArenaWallTriangle>());
            using var obstacles = query.ToEntityArray(Allocator.Temp);
            float first = float.PositiveInfinity;
            Entity hit = Entity.Null;
            foreach (var obstacle in obstacles)
            foreach (var triangle in EntityManager.GetBuffer<ArenaWallTriangle>(obstacle, true))
            {
                CheckEdge(triangle.A, triangle.B, obstacle);
                CheckEdge(triangle.B, triangle.C, obstacle);
                CheckEdge(triangle.C, triangle.A, obstacle);
            }
            return hit == Entity.Null || hit == target;

            void CheckEdge(float2 a, float2 b, Entity obstacle)
            {
                float2 ray = to - from, edge = b - a;
                float cross = math.determinant(new float2x2(ray, edge));
                if (math.abs(cross) < 1e-6f) return;
                float t = math.determinant(new float2x2(a - from, edge)) / cross;
                float u = math.determinant(new float2x2(a - from, ray)) / cross;
                if (t <= 0 || t >= 1 - 1e-5f || t >= first || u < 0 || u > 1) return;
                first = t;
                hit = obstacle;
            }
        }
    }
}
