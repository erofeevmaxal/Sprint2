using Sprint2.Equipment;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Execution
{
    public sealed partial class ObjectProgramContext
    {
        public T ReadWorld<T>(WorldExpression<T> expression)
        {
            Entity target = expression.Target == null ? Entity.Null : Resolve(expression.Target);
            object result = expression.Value switch
            {
                WorldValue.ObjectTeam => (TeamColor)ColorOf(RequireObject(target, expression)),
                WorldValue.ObjectType => KindOf(RequireObject(target, expression)),
                WorldValue.BuildingAvailable => BuildingInteraction.IsAvailable(manager, robot, target),
                WorldValue.BuildingOwner => (TeamColor)ColorOf(RequireBuilding(target, expression)),
                WorldValue.BuildingKind => manager.HasComponent<WorldObject>(target)
                    ? manager.GetComponentData<WorldObject>(target).Building : BuildingKind.None,
                WorldValue.BuildingArea => default(MapReference),
                WorldValue.BuildingPercent => BuildingPercent(target, expression),
                WorldValue.NearbyObjects => ListObjects(null, math.max(0, ProgramExpressionEvaluator.Number(expression.Radius, this))),
                WorldValue.MatchingObjects => ListObjects(expression.Predicate, float.PositiveInfinity),
                WorldValue.HasPaint => RobotPaint.TryRead(manager, robot, out var paint) && paint.Amount > 0,
                WorldValue.AbilityKind => (AbilityKind)ModuleOf(RequireObject(target, expression)),
                WorldValue.AbilityCost => 0,
                WorldValue.AbilityReady => false,
                _ => throw new ProgramEvaluationException(expression.SourceBlockId, "Параметр не поддерживается.")
            };
            return (T)result;
        }

        internal bool AreaBounds(MapReference area, out float2 min, out float2 max)
        {
            min = new float2(area.Minimum.X, area.Minimum.Y);
            max = new float2(area.Maximum.X, area.Maximum.Y);
            return area.Kind == MapReferenceKind.Rectangle;
        }

        private Entity RequireObject(Entity target, ProgramNode source) => target != Entity.Null ? target
            : throw new ProgramEvaluationException(source.SourceBlockId, "Объект не найден.");

        private Entity RequireBuilding(Entity target, ProgramNode source)
        {
            if (KindOf(RequireObject(target, source)) != ObjectKind.Building)
                throw new ProgramEvaluationException(source.SourceBlockId, "Ожидается постройка.");
            return target;
        }

        private ObjectKind KindOf(Entity target)
        {
            if (manager.HasComponent<RobotIdentity>(target)) return ObjectKind.Robot;
            if (manager.HasComponent<ModulePickup>(target)) return ObjectKind.Upgrade;
            return manager.GetComponentData<WorldObject>(target).Type switch
            {
                WorldObjectType.Module => ObjectKind.Upgrade,
                WorldObjectType.Wall => ObjectKind.Wall,
                _ => ObjectKind.Building
            };
        }

        private int BuildingPercent(Entity target, ProgramNode source)
        {
            RequireBuilding(target, source);
            return 0;
        }

        private ObjectToken[] ListObjects(Expression<bool> predicate, float maxDistance)
        {
            var matches = FindObjects(ObjectQuery.Nearest, predicate, maxDistance);
            var list = new ObjectToken[matches.Count];
            for (int i = 0; i < list.Length; i++) list[i] = new ObjectToken(matches[i].Id);
            return list;
        }

        private ModuleKind ModuleOf(Entity entity)
        {
            if (manager.HasComponent<ModulePickup>(entity)) return manager.GetComponentData<ModulePickup>(entity).Kind;
            return ModuleKind.None;
        }

    }
}
