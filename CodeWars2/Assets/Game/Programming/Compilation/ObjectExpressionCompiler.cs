using System.Xml.Linq;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Compilation
{
    internal static class ObjectExpressionCompiler
    {
        public static ObjectExpression Object(XElement block)
        {
            string id = BlockXml.Id(block);
            switch (BlockXml.Type(block))
            {
                case MapReference.ObjectBlock:
                    var reference = MapReference.Read(MapReference.ObjectBlock, BlockXml.Field(block, "OBJECT"));
                    if (reference.Kind == MapReferenceKind.None) throw new BlockCompilationException(block, "Выбери объект на карте.");
                    return new ObjectExpression(id, ObjectQuery.Reference, reference.Id);
                case "unit_get": return new ObjectExpression(id, ObjectQuery.Variable, variable: BlockXml.Field(block, "NAME"));
                case "unit_self": return new ObjectExpression(id, ObjectQuery.Self);
                case "unit_request_object": return new ObjectExpression(id, ObjectQuery.PlayerAnswer);
                case "unit_list_get": return new ObjectExpression(id, ObjectQuery.ListItem,
                    list: ObjectList(BlockXml.Value(block, "LIST")), index: ExpressionCompiler.Number(BlockXml.Value(block, "INDEX")));
                case "unit_nearest_object":
                    var kind = BlockXml.Connection(block, "value", "KIND");
                    return new ObjectExpression(id, ObjectQuery.Nearest, predicate: kind == null ? null :
                        new ValueEqualityExpression(id, new WorldExpression<ObjectKind>(id, WorldValue.ObjectType,
                            new ObjectExpression(id, ObjectQuery.Candidate)), Value(kind)));
                case "unit_nearest_enemy": return new ObjectExpression(id, ObjectQuery.Enemy);
                case "unit_nearest_building": return new ObjectExpression(id, ObjectQuery.Building);
                case "unit_nearest_matching": return new ObjectExpression(id, ObjectQuery.Nearest,
                    predicate: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")));
                case "unit_base":
                    string owner = BlockXml.Field(block, "OWNER");
                    if (owner != "Own" && owner != "Enemy") throw new BlockCompilationException(block, "Выбери чья база.");
                    return new ObjectExpression(id, owner == "Own" ? ObjectQuery.OwnBase : ObjectQuery.EnemyBase);
                case "unit_candidate":
                    if (!InsidePredicate(block)) throw new BlockCompilationException(block, "Кандидат доступен внутри фильтра объектов.");
                    return new ObjectExpression(id, ObjectQuery.Candidate);
                default: throw new BlockCompilationException(block, "Ожидается ссылка на объект.");
            }
        }

        public static ProgramNode Value(XElement block)
        {
            switch (BlockXml.Type(block))
            {
                case "unit_map_object": case "unit_self": case "unit_nearest_object":
                case "unit_nearest_enemy": case "unit_nearest_building": case "unit_nearest_matching":
                case "unit_base": case "unit_candidate": case "unit_request_object": case "unit_list_get": return Object(block);
                case "unit_get": return new VariableExpression<object>(BlockXml.Id(block), BlockXml.Field(block, "NAME"));
                case "unit_entity_position": case "unit_position": case MapReference.PointBlock: case "unit_request_point": return Position(block);
                case MapReference.AreaBlock: case "unit_area_from_points": case "unit_building_area": return Area(block);
                case "unit_bool": case "unit_not": case "unit_compare": case "unit_logic": case "unit_object_near": case "unit_action_succeeded":
                    return ExpressionCompiler.Boolean(block);
                default: return WorldExpressionCompiler.Read(block) ?? ExpressionCompiler.Number(block);
            }
        }

        internal static Expression<ObjectToken[]> ObjectList(XElement block) => BlockXml.Type(block) == "unit_get"
            ? new VariableExpression<ObjectToken[]>(BlockXml.Id(block), BlockXml.Field(block, "NAME"))
            : WorldExpressionCompiler.Read(block) as Expression<ObjectToken[]>
                ?? throw new BlockCompilationException(block, "Ожидается список объектов.");

        public static Expression<PositionValue> Position(XElement block)
        {
            string id = BlockXml.Id(block);
            switch (BlockXml.Type(block))
            {
                case "unit_entity_position": return new PositionExpression(id, Object(BlockXml.Value(block, "ENTITY")));
                case "unit_request_point": return new PlayerPointExpression(id);
                case MapReference.PointBlock:
                    var point = MapReference.Read(MapReference.PointBlock, BlockXml.Field(block, "POINT"));
                    if (point.Kind == MapReferenceKind.None) throw new BlockCompilationException(block, "Выбери точку на карте.");
                    return new LiteralExpression<PositionValue>(id, point.Minimum);
                case "unit_position":
                    throw new BlockCompilationException(block, "Замени ввод координат блоком «Точка на карте».");
                case "unit_get": return new VariableExpression<PositionValue>(id, BlockXml.Field(block, "NAME"));
                default: return WorldExpressionCompiler.Read(block) as Expression<PositionValue>
                    ?? throw new BlockCompilationException(block, "Ожидается позиция.");
            }
        }

        internal static Expression<MapReference> Area(XElement block)
        {
            string id = BlockXml.Id(block);
            switch (BlockXml.Type(block))
            {
                case MapReference.AreaBlock:
                    var area = MapReference.Read(MapReference.AreaBlock, BlockXml.Field(block, "AREA"));
                    if (area.Kind == MapReferenceKind.None) throw new BlockCompilationException(block, "Выбери область на карте.");
                    return new LiteralExpression<MapReference>(id, area);
                case "unit_area_from_points":
                    return new AreaExpression(id, Position(BlockXml.Value(block, "FIRST")), Position(BlockXml.Value(block, "SECOND")));
                case "unit_building_area":
                    return new WorldExpression<MapReference>(id, WorldValue.BuildingArea, Object(BlockXml.Value(block, "ENTITY")));
                case "unit_get": return new VariableExpression<MapReference>(id, BlockXml.Field(block, "NAME"));
                default: throw new BlockCompilationException(block, "Ожидается область.");
            }
        }

        private static bool InsidePredicate(XElement block)
        {
            foreach (var parent in block.Ancestors())
            {
                if (parent.Name.LocalName != "value" || (string)parent.Attribute("name") != "PREDICATE") continue;
                if (BlockXml.Type(parent.Parent) is "unit_nearest_matching" or "unit_matching_objects") return true;
            }
            return false;
        }
    }
}
