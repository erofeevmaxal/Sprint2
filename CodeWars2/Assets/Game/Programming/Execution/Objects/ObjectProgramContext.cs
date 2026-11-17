using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.WorldObjects;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public sealed partial class ObjectProgramContext : IProgramEvaluationContext
    {
        private readonly EntityManager manager;
        private readonly Entity robot;
        private readonly ProgramExecution execution;
        private readonly Entity executor;
        private readonly double now;
        private readonly float requestCooldown;

        public ObjectProgramContext(EntityManager manager, Entity robot, ProgramExecution execution,
            Entity executor = default, double now = 0, float requestCooldown = 5)
        {
            this.manager = manager;
            this.robot = robot;
            this.execution = execution;
            this.executor = executor;
            this.now = now;
            this.requestCooldown = requestCooldown;
        }

        public object ReadVariable(string name) => execution.Variables.TryGetValue(name, out var value) ? value : null;
        public bool LastActionSucceeded => execution.LastActionSucceeded;

        public float2 TargetPosition(ProgramNode target)
        {
            var value = Evaluate(target);
            if (value is PositionValue point) return new float2(point.X, point.Y);
            if (value is ObjectToken token)
            {
                var entity = Resolve(new ObjectExpression(target.SourceBlockId, ObjectQuery.Reference, token.Id));
                if (entity != Entity.Null) return manager.GetComponentData<LocalTransform>(entity).Position.xy;
            }
            throw new ProgramEvaluationException(target.SourceBlockId, "Цель не найдена: нужен объект или позиция.");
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
                case DistanceExpression distance:
                    return (int)math.floor(math.distance(TargetPosition(distance.Target), manager.GetComponentData<LocalTransform>(robot).Position.xy));
                case Expression<int> number: return ProgramExpressionEvaluator.Number(number, this);
                case Expression<bool> boolean: return ProgramExpressionEvaluator.Boolean(boolean, this);
                case VariableExpression<object> variable:
                    return ReadVariable(variable.Name) ?? throw new ProgramEvaluationException(node.SourceBlockId, $"Переменная «{variable.Name}» не задана.");
                case ObjectExpression reference:
                    return Token(Resolve(reference));
                case VariableExpression<PositionValue> variable:
                    return ProgramExpressionEvaluator.Read<PositionValue>(this, variable.Name, node.SourceBlockId);
                case VariableExpression<MapReference> variable:
                    return ProgramExpressionEvaluator.Read<MapReference>(this, variable.Name, node.SourceBlockId);
                case VariableExpression<ObjectToken[]> variable:
                    return ProgramExpressionEvaluator.Read<ObjectToken[]>(this, variable.Name, node.SourceBlockId);
                case LiteralExpression<PositionValue> pointValue: return pointValue.Value;
                case PlayerPointExpression request: return ReadAnswer(request, PlayerRequestKind.Point);
                case LiteralExpression<MapReference> area: return area.Value;
                case AreaExpression rectangle:
                    var first = (PositionValue)Evaluate(rectangle.First);
                    var second = (PositionValue)Evaluate(rectangle.Second);
                    return new MapReference(MapReferenceKind.Rectangle,
                        minimum: new PositionValue(math.min(first.X, second.X), math.min(first.Y, second.Y)),
                        maximum: new PositionValue(math.max(first.X, second.X), math.max(first.Y, second.Y)));
                case LiteralExpression<TeamColor> team: return team.Value;
                case LiteralExpression<ObjectKind> kind: return kind.Value;
                case LiteralExpression<BuildingKind> kind: return kind.Value;
                case LiteralExpression<AbilityKind> ability: return ability.Value;
                case WorldExpression<TeamColor> team: return ReadWorld(team);
                case WorldExpression<ObjectKind> kind: return ReadWorld(kind);
                case WorldExpression<BuildingKind> kind: return ReadWorld(kind);
                case WorldExpression<MapReference> area: return ReadWorld(area);
                case WorldExpression<AbilityKind> ability: return ReadWorld(ability);
                case WorldExpression<PositionValue> point: return ReadWorld(point);
                case WorldExpression<ObjectToken[]> objects: return ReadWorld(objects);
                case PositionExpression position:
                    var target = Resolve(position.Target);
                    if (target == Entity.Null) throw new ProgramEvaluationException(node.SourceBlockId, "Объект не найден.");
                    var coordinates = manager.GetComponentData<LocalTransform>(target).Position;
                    return new PositionValue(coordinates.x, coordinates.y);
                default: throw new ProgramEvaluationException(node.SourceBlockId, "Неподдерживаемое значение.");
            }
        }
    }
}
