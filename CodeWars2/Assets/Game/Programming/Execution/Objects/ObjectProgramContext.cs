using Sprint2.Affiliation;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.WorldObjects.MovablePOI;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public sealed class ObjectProgramContext : IProgramEvaluationContext
    {
        private readonly EntityManager manager;
        private readonly Entity robot;
        private readonly ProgramExecution execution;

        public ObjectProgramContext(EntityManager manager, Entity robot, ProgramExecution execution)
        {
            this.manager = manager;
            this.robot = robot;
            this.execution = execution;
        }

        public object ReadVariable(string name) => execution.Variables.TryGetValue(name, out var value) ? value : null;
        public bool LastActionSucceeded => execution.LastActionSucceeded;

        public Entity Resolve(ObjectExpression expression, bool commandRange = false)
        {
            if (expression.Query == ObjectQuery.Self) return robot;
            int id = expression.Query == ObjectQuery.Variable
                ? ProgramExpressionEvaluator.Read<ObjectToken>(this, expression.Variable, expression.SourceBlockId).Id
                : expression.ObjectId;
            if (expression.Query != ObjectQuery.NearestPainter && id == 0) return Entity.Null;
            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation));
            using var candidates = query.ToEntityArray(Allocator.Temp);
            Entity nearest = Entity.Null;
            float best = float.MaxValue;
            foreach (var candidate in candidates)
            {
                if (expression.Query != ObjectQuery.NearestPainter)
                {
                    if (manager.GetComponentData<ObjectReferenceId>(candidate).Value == id) return candidate;
                    continue;
                }
                if (!manager.HasComponent<MovablePainter>(candidate) || !CanControl(candidate)) continue;
                float distance = math.distance(manager.GetComponentData<LocalTransform>(robot).Position.xy,
                    manager.GetComponentData<LocalTransform>(candidate).Position.xy);
                if (commandRange && distance > manager.GetComponentData<MovablePainter>(candidate).CommandRadius) continue;
                if (distance >= best) continue;
                best = distance;
                nearest = candidate;
            }
            return nearest;
        }

        public bool CanControl(Entity target)
        {
            var color = manager.GetComponentData<ColorAffiliation>(target).Color;
            return color == AffiliationColor.Neutral || color == manager.GetComponentData<ColorAffiliation>(robot).Color;
        }

        public bool IsNear(ObjectExpression target, float radius)
        {
            var entity = Resolve(target);
            return entity != Entity.Null && math.distance(manager.GetComponentData<LocalTransform>(entity).Position.xy,
                manager.GetComponentData<LocalTransform>(robot).Position.xy) <= math.max(0, radius);
        }

        public object Evaluate(ProgramNode node)
        {
            switch (node)
            {
                case Expression<int> number: return ProgramExpressionEvaluator.Number(number, this);
                case Expression<bool> boolean: return ProgramExpressionEvaluator.Boolean(boolean, this);
                case VariableExpression<object> variable:
                    return ReadVariable(variable.Name) ?? throw new ProgramEvaluationException(node.SourceBlockId, $"Переменная «{variable.Name}» не задана.");
                case ObjectExpression reference:
                    var entity = Resolve(reference);
                    return new ObjectToken(entity == Entity.Null ? 0 : manager.GetComponentData<ObjectReferenceId>(entity).Value);
                case VariableExpression<PositionValue> variable:
                    return ProgramExpressionEvaluator.Read<PositionValue>(this, variable.Name, node.SourceBlockId);
                case PositionExpression position:
                    if (position.Target == null)
                        return new PositionValue(ProgramExpressionEvaluator.Number(position.X, this), ProgramExpressionEvaluator.Number(position.Y, this));
                    var target = Resolve(position.Target);
                    if (target == Entity.Null) throw new ProgramEvaluationException(node.SourceBlockId, "Объект не найден.");
                    var point = manager.GetComponentData<LocalTransform>(target).Position;
                    return new PositionValue(point.x, point.y);
                default: throw new ProgramEvaluationException(node.SourceBlockId, "Неподдерживаемое значение.");
            }
        }
    }
}
