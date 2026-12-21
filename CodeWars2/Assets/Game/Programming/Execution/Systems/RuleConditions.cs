using Sprint2.Arena;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Combat;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private void SelectLine(ChooseLine program, ProgramExecution execution, Entity robot)
        {
            execution.ActiveLine = FirstMatch(program, execution, robot, true, out var target, out var signal, out var body);
            execution.ConditionTarget = target;
            var test = execution.ActiveLine?.Predicate;
            execution.ConditionPosition = test?.NeedsPoint == true && !test.CombatEvent && target == Entity.Null
                ? (float2)program.Book.Find(test.Point).Position : default;
            execution.Received = signal;
            if (body != null) execution.Frames.Add(new ExecutionFrame(body, 1));
        }

        private RuleLine FirstMatch(ChooseLine program, ProgramExecution execution, Entity robot, bool select,
            out Entity target, out RuleSignal signal, out Model.Commands.SequenceCommand sequence)
        {
            target = Entity.Null;
            signal = default;
            sequence = null;
            if (select) execution.ActiveSignalEvent = false;
            uint checkedSignalEvents = 0;
            RuleLine chosen = null;

            foreach (var (line, body) in program.Lines)
            {
                var test = line.Predicate;
                if (test.OwnDeath) continue;
                bool tracking = !select && execution.ActiveLine == line;
                bool triggered = tracking && execution.ActiveSignalEvent;
                RuleSignal message = default;
                bool received = line.SignalTest == null || triggered ||
                    Receive(line, robot, execution, out message, out triggered);
                if (triggered && select) checkedSignalEvents |= 1u << (int)line.SignalTest.Signal;

                Entity subject = Entity.Null;
                bool matches = test.Kind == BlockKind.Signal || (test.CombatEvent
                    ? tracking || CombatMatches(execution, test, out subject)
                    : Matches(test, program.Book, robot, out subject));
                if (select && test.CombatEvent) execution.CombatEvents.Remove(test);
                if (!received || !matches) continue;

                chosen = line;
                target = subject;
                if (select) execution.ActiveSignalEvent = triggered;
                if (line.SignalTest != null && line.Actions.Exists(action => action.UsesSignal)) signal = message;
                sequence = body;
                break;
            }

            // A scan can try several rows of one color. It consumes only one message per color.
            // Path interruption probes never consume pending events.
            for (int color = 0; checkedSignalEvents != 0; color++, checkedSignalEvents >>= 1)
                if ((checkedSignalEvents & 1) != 0) execution.SignalEvents.Remove((SignalColor)color);
            return chosen;
        }

        private bool Matches(RuleBlock test, RuleBook book, Entity robot, out Entity target)
        {
            target = Entity.Null;
            switch (test.Kind)
            {
                case BlockKind.Always:
                    return true;
                case BlockKind.Zone:
                    return EntityManager.HasComponent<CombatHealth>(robot) &&
                        EntityManager.GetComponentData<CombatHealth>(robot).OnEnemyTerritory != test.OwnZone;
                case BlockKind.Paint:
                    return EntityManager.HasComponent<RobotAttack>(robot) &&
                        MatchesPaint(test.Paint, EntityManager.GetComponentData<RobotAttack>(robot));
                case BlockKind.AtPoint:
                    var marker = book.Find(test.Point);
                    if (!marker.IsObject)
                        return CellNavigationTarget.AtMarker(Position(robot), marker.Position, test.Amount);

                    target = marker.Bound;
                    float distance = TargetContactDistance.TryGetApproach(EntityManager, robot, target, out _, out float gap)
                        ? gap : math.distance(Position(robot), Position(target));
                    return distance <= test.Amount + NavigateIntent.ArrivalTolerance;
                case BlockKind.Health:
                    if (test.Target == RuleTarget.Self)
                    {
                        target = robot;
                        return MatchesHealth(test, robot);
                    }

                    float radius = test.Amount == 0 ? float.PositiveInfinity : test.Amount;
                    if (test.Target != RuleTarget.Point)
                        target = Nearest(robot, test.Target, radius, health: test);
                    else
                    {
                        target = book.Find(test.Point).Bound;
                        return MatchesHealth(test, target) && math.distance(Position(robot), Position(target)) <= radius;
                    }
                    return target != Entity.Null;
                case BlockKind.Enemy:
                case BlockKind.Nearby:
                    float minimum = test.MinimumDistance ? test.Amount : 0;
                    float maximum = !test.MinimumDistance && test.Amount > 0 ? test.Amount : float.PositiveInfinity;
                    if (test.Target != RuleTarget.Point)
                        target = Nearest(robot, test.Target, maximum, visible: true, minimum: minimum);
                    else
                    {
                        var point = book.Find(test.Point);
                        target = point.Bound;
                        var from = Position(robot);
                        var to = point.IsObject ? Position(target) : (float2)point.Position;
                        float separation = math.distance(from, to);
                        return separation >= minimum && separation <= maximum && VisibleObject(from, to, target);
                    }
                    return target != Entity.Null;
                default:
                    return false;
            }
        }

        internal static bool MatchesPaint(PaintTest test, RobotAttack attack) => test switch
        {
            PaintTest.Empty => attack.Paint <= 0,
            PaintTest.Full => attack.MaxPaint > 0 && attack.Paint >= attack.MaxPaint,
            PaintTest.BelowHalf => attack.Paint < attack.MaxPaint * 0.5f,
            PaintTest.AboveHalf => attack.Paint > attack.MaxPaint * 0.5f,
            _ => false
        };

        private float2 Position(Entity entity) => EntityManager.GetComponentData<LocalTransform>(entity).Position.xy;

        private bool MatchesHealth(RuleBlock test, Entity item)
        {
            if (!EntityManager.HasComponent<CombatHealth>(item)) return false;
            var health = EntityManager.GetComponentData<CombatHealth>(item);
            if (health.Current <= 0 || health.Maximum <= 0) return false;

            float threshold = health.Maximum * test.HealthSixths / 6f;
            return test.AboveHealth ? health.Current > threshold : health.Current < threshold;
        }

        private Entity Nearest(Entity robot, RuleTarget kind, float radius = float.PositiveInfinity, bool visible = false,
            float minimum = 0, RuleBlock health = null)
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

                if (health != null && !MatchesHealth(health, item)) continue;

                var point = Position(item);
                float distance = math.distancesq(origin, point);
                if (distance < minimum * minimum || distance > best || visible && !VisibleObject(origin, point, item)) continue;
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

            // Bases have physics colliders but no wall triangles.
            var raycast = new RaycastInput
            {
                Start = new float3(from, 0), End = new float3(to, 0), Filter = CollisionFilter.Default
            };
            foreach (var (item, pose, collider, entity) in SystemAPI.Query<RefRO<WorldObject>,
                         RefRO<LocalTransform>, RefRO<PhysicsCollider>>().WithEntityAccess())
            {
                if (item.ValueRO.Type != WorldObjectType.Building || !collider.ValueRO.Value.IsCreated) continue;
                var body = new RigidBody
                {
                    Collider = collider.ValueRO.Value,
                    WorldFromBody = new RigidTransform(pose.ValueRO.Rotation, pose.ValueRO.Position),
                    Scale = pose.ValueRO.Scale
                };
                if (!body.CastRay(raycast, out var contact) || contact.Fraction >= first) continue;
                first = contact.Fraction;
                hit = entity;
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
