using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Equipment;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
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
                WorldValue.BuildingOwner => (TeamColor)ColorOf(RequireBuilding(target, expression)),
                WorldValue.BuildingKind => manager.HasComponent<WorldObject>(target)
                    ? manager.GetComponentData<WorldObject>(target).Building : BuildingKind.None,
                WorldValue.BuildingArea => target == Entity.Null
                    ? default(MapReference) : new MapReference(MapReferenceKind.Zone, Token(target).Id),
                WorldValue.BuildingPercent => BuildingPercent(target, expression.Share, expression),
                WorldValue.NearbyObjects => ListObjects(null, math.max(0, ProgramExpressionEvaluator.Number(expression.Radius, this))),
                WorldValue.MatchingObjects => ListObjects(expression.Predicate, float.PositiveInfinity),
                WorldValue.SourcePaint => SourcePaint(),
                WorldValue.SourceConnected => RobotPaintTransfer.FindSource(manager, robot) != Entity.Null,
                WorldValue.NearestConnectedPoint => NearestConnectedPoint(expression),
                WorldValue.AbilityKind => (AbilityKind)ModuleOf(RequireObject(target, expression)),
                WorldValue.AbilityCost => ModuleCost(ModuleOf(robot)),
                WorldValue.AbilityReady => ModuleOf(robot) != ModuleKind.None && manager.HasComponent<RobotPaint>(robot)
                    && manager.GetComponentData<RobotPaint>(robot).Amount >= ModuleCost(ModuleOf(robot)),
                WorldValue.RequestReady => execution.CanRequest,
                _ => throw new ProgramEvaluationException(expression.SourceBlockId, "Параметр не поддерживается.")
            };
            return (T)result;
        }

        internal bool AreaBounds(MapReference area, out float2 min, out float2 max)
        {
            min = new float2(area.Minimum.X, area.Minimum.Y);
            max = new float2(area.Maximum.X, area.Maximum.Y);
            if (area.Kind == MapReferenceKind.Rectangle) return true;
            if (area.Kind != MapReferenceKind.Zone || !TryBuildingZone(area.Id, out var zone)) return false;

            min = zone.Minimum;
            max = min + zone.SideCells;
            return true;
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
            return manager.GetComponentData<WorldObject>(target).Type switch
            {
                WorldObjectType.Module => ObjectKind.Ability,
                WorldObjectType.MovablePoi => ObjectKind.Movable,
                _ => ObjectKind.Building
            };
        }

        private int BuildingPercent(Entity target, TerritoryShare share, ProgramNode source)
        {
            if (!TryBuildingZone(Token(RequireBuilding(target, source)).Id, out var zone) || zone.TotalCells == 0) return 0;

            int own = ColorOf(robot) == AffiliationColor.Blue ? zone.BlueCells : zone.RedCells;
            int count = share switch
            {
                TerritoryShare.Own => own,
                TerritoryShare.Enemy => zone.BlueCells + zone.RedCells - own,
                _ => zone.NeutralCells
            };
            return (int)math.round(100f * count / zone.TotalCells);
        }

        private bool TryBuildingZone(int id, out BuildingZone result)
        {
            using var query = manager.CreateEntityQuery(typeof(SpawnPoint), typeof(BuildingZone));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                if (manager.GetComponentData<SpawnPoint>(entity).ObjectId != id) continue;
                result = manager.GetComponentData<BuildingZone>(entity);
                return true;
            }
            result = default;
            return false;
        }

        private ObjectToken[] ListObjects(Expression<bool> predicate, float maxDistance)
        {
            var matches = FindObjects(ObjectQuery.Nearest, predicate, maxDistance);
            var list = new ObjectToken[matches.Count];
            for (int i = 0; i < list.Length; i++) list[i] = new ObjectToken(matches[i].Id);
            return list;
        }

        private int SourcePaint()
        {
            var source = RobotPaintTransfer.FindSource(manager, robot, float.Epsilon);
            return source == Entity.Null ? 0 : (int)math.floor(manager.GetComponentData<PaintSource>(source).Amount);
        }

        private PositionValue NearestConnectedPoint(ProgramNode source)
        {
            if (RobotPaintTransfer.TryNearestConnectedPoint(manager, robot, out var position,
                    requireReachable: executor != Entity.Null))
                return new PositionValue(position.x, position.y);
            throw new ProgramEvaluationException(source.SourceBlockId, "Нет доступной клетки, подключённой к источнику.");
        }

        private ModuleKind ModuleOf(Entity entity)
        {
            if (manager.HasComponent<ModulePickup>(entity)) return manager.GetComponentData<ModulePickup>(entity).Kind;
            return manager.HasComponent<RobotEquipment>(entity)
                ? manager.GetComponentData<RobotEquipment>(entity).Kind : ModuleKind.None;
        }

        private static int ModuleCost(ModuleKind kind) => kind == ModuleKind.Painter ? RobotPainterSystem.PaintCost : 0;
    }
}
