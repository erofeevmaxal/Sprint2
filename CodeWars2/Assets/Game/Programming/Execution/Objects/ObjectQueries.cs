using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.MovablePOI;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public sealed partial class ObjectProgramContext
    {
        private Entity candidate;

        public Entity Resolve(ObjectExpression expression)
        {
            switch (expression.Query)
            {
                case ObjectQuery.Self: return robot;
                case ObjectQuery.Candidate: return candidate;
                case ObjectQuery.PlayerAnswer:
                    return ResolveId(((ObjectToken)ReadAnswer(expression, PlayerRequestKind.Object)).Id);
                case ObjectQuery.ListItem:
                    var list = (ObjectToken[])Evaluate(expression.List);
                    int index = ProgramExpressionEvaluator.Number(expression.Index, this);
                    return index >= 0 && index < list.Length ? ResolveId(list[index].Id) : Entity.Null;
                case ObjectQuery.Reference: return ResolveId(expression.ObjectId);
                case ObjectQuery.Variable:
                    return ResolveId(ProgramExpressionEvaluator.Read<ObjectToken>(this, expression.Variable, expression.SourceBlockId).Id);
                default:
                    var matches = FindObjects(expression.Query, expression.Predicate);
                    return matches.Count == 0 ? Entity.Null : matches[0].Entity;
            }
        }

        private Entity ResolveId(int id)
        {
            if (id == 0) return Entity.Null;

            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
                if (manager.GetComponentData<ObjectReferenceId>(entity).Value == id) return entity;
            return Entity.Null;
        }

        private ObjectToken Token(Entity entity) => new ObjectToken(entity == Entity.Null ||
            !manager.HasComponent<ObjectReferenceId>(entity) ? 0 : manager.GetComponentData<ObjectReferenceId>(entity).Value);

        private List<(Entity Entity, int Id, float Distance)> FindObjects(ObjectQuery kind, Expression<bool> predicate,
            float maxDistance = float.PositiveInfinity)
        {
            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation));
            using var entities = query.ToEntityArray(Allocator.Temp);
            var position = manager.GetComponentData<LocalTransform>(robot).Position.xy;
            var ownColor = ColorOf(robot);
            var matches = new List<(Entity Entity, int Id, float Distance)>();
            foreach (var entity in entities)
            {
                if (entity == robot) continue;
                int id = Token(entity).Id;
                if (id == 0 || !MatchesKind(entity, kind, ownColor)) continue;

                float distance = math.distancesq(position, manager.GetComponentData<LocalTransform>(entity).Position.xy);
                if (distance > maxDistance * maxDistance || !MatchesPredicate(entity, predicate)) continue;
                matches.Add((entity, id, distance));
            }
            matches.Sort((left, right) => left.Distance != right.Distance
                ? left.Distance.CompareTo(right.Distance) : left.Id.CompareTo(right.Id));
            return matches;
        }

        private bool MatchesPredicate(Entity entity, Expression<bool> predicate)
        {
            if (predicate == null) return true;
            var previous = candidate;
            candidate = entity;
            try { return ProgramExpressionEvaluator.Boolean(predicate, this); }
            finally { candidate = previous; }
        }

        private bool MatchesKind(Entity entity, ObjectQuery kind, AffiliationColor ownColor)
        {
            if (kind == ObjectQuery.Nearest) return true;
            var color = ColorOf(entity);
            if (kind == ObjectQuery.Enemy)
                return color != ownColor && color != AffiliationColor.Neutral && manager.HasComponent<RobotIdentity>(entity);
            if (kind == ObjectQuery.NearestPainter)
                return (color == ownColor || color == AffiliationColor.Neutral) && manager.HasComponent<MovablePainter>(entity);

            if (!manager.HasComponent<WorldObject>(entity)) return false;
            var type = manager.GetComponentData<WorldObject>(entity).Type;
            return kind switch
            {
                ObjectQuery.Building => type is WorldObjectType.PlayerBase or WorldObjectType.StationaryPoi,
                ObjectQuery.OwnBase => type == WorldObjectType.PlayerBase && color == ownColor,
                ObjectQuery.EnemyBase => type == WorldObjectType.PlayerBase && color != ownColor && color != AffiliationColor.Neutral,
                _ => false
            };
        }

        private AffiliationColor ColorOf(Entity entity) => manager.GetComponentData<ColorAffiliation>(entity).Color;
    }
}
