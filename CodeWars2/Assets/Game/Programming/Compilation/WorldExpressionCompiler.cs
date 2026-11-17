using System;
using System.Xml.Linq;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.WorldObjects;

namespace Sprint2.Programming.Compilation
{
    internal static class WorldExpressionCompiler
    {
        internal static ProgramNode Read(XElement block)
        {
            string id = BlockXml.Id(block);
            ObjectExpression Target() => ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY"));
            return BlockXml.Type(block) switch
            {
                "unit_entity_team" => new WorldExpression<TeamColor>(id, WorldValue.ObjectTeam, Target()),
                "unit_entity_type" => new WorldExpression<ObjectKind>(id, WorldValue.ObjectType, Target()),
                "unit_object_property" => BlockXml.Field(block, "PROPERTY") switch
                {
                    "Position" => new PositionExpression(id, Target()),
                    "Team" => new WorldExpression<TeamColor>(id, WorldValue.ObjectTeam, Target()),
                    "Kind" => new WorldExpression<ObjectKind>(id, WorldValue.ObjectType, Target()),
                    _ => throw new BlockCompilationException(block, "Неизвестный параметр объекта.")
                },
                "unit_building_available" => new WorldExpression<bool>(id, WorldValue.BuildingAvailable, Target()),
                "unit_building_owner" => new WorldExpression<TeamColor>(id, WorldValue.BuildingOwner, Target()),
                "unit_building_kind" => new WorldExpression<BuildingKind>(id, WorldValue.BuildingKind, Target()),
                "unit_building_kind_value" => new LiteralExpression<BuildingKind>(id, Option<BuildingKind>(block, "KIND")),
                "unit_building_percent" => new WorldExpression<int>(id, WorldValue.BuildingPercent, Target(),
                    share: Option<TerritoryShare>(block, "SHARE")),
                "unit_team_value" => new LiteralExpression<TeamColor>(id, Option<TeamColor>(block, "TEAM")),
                "unit_kind_value" => new LiteralExpression<ObjectKind>(id, Option<ObjectKind>(block, "KIND")),
                "unit_nearby" => new WorldExpression<ObjectToken[]>(id, WorldValue.NearbyObjects,
                    radius: ExpressionCompiler.Number(BlockXml.Value(block, "RADIUS"))),
                "unit_matching_objects" => new WorldExpression<ObjectToken[]>(id, WorldValue.MatchingObjects,
                    predicate: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE"))),
                "unit_source_paint" => new WorldExpression<int>(id, WorldValue.SourcePaint),
                "unit_has_paint" => new WorldExpression<bool>(id, WorldValue.HasPaint),
                "unit_source_connected" => new WorldExpression<bool>(id, WorldValue.SourceConnected),
                "unit_nearest_connected_point" => new WorldExpression<PositionValue>(id, WorldValue.NearestConnectedPoint),
                "unit_ability_kind" => new WorldExpression<AbilityKind>(id, WorldValue.AbilityKind, Target()),
                "unit_ability_kind_value" => new LiteralExpression<AbilityKind>(id, Option<AbilityKind>(block, "KIND")),
                "unit_ability_ready" => new WorldExpression<bool>(id, WorldValue.AbilityReady),
                "unit_ability_cost" => new WorldExpression<int>(id, WorldValue.AbilityCost),
                "unit_request_ready" => new WorldExpression<bool>(id, WorldValue.RequestReady),
                _ => null
            };
        }

        internal static T Option<T>(XElement block, string name) where T : struct, Enum
        {
            string value = BlockXml.Field(block, name);
            if (Enum.TryParse<T>(value, out var option) && Enum.IsDefined(typeof(T), option)) return option;
            throw new BlockCompilationException(block, $"Неизвестный вариант поля {name}.");
        }
    }
}
