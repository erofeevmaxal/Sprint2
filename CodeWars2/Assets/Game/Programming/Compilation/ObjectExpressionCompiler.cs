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
                case "unit_map_object":
                    string reference = BlockXml.Field(block, "OBJECT").Split('|')[0];
                    if (!int.TryParse(reference, out int objectId) || objectId == 0)
                        throw new BlockCompilationException(block, "Выбери объект на карте.");
                    return new ObjectExpression(id, ObjectQuery.Reference, objectId);
                case "unit_get": return new ObjectExpression(id, ObjectQuery.Variable, variable: BlockXml.Field(block, "NAME"));
                case "unit_nearest_painter": return new ObjectExpression(id, ObjectQuery.NearestPainter);
                case "unit_self": return new ObjectExpression(id, ObjectQuery.Self);
                default: throw new BlockCompilationException(block, "Ожидается ссылка на объект.");
            }
        }

        public static ProgramNode Value(XElement block)
        {
            switch (BlockXml.Type(block))
            {
                case "unit_map_object": case "unit_nearest_painter": case "unit_self": return Object(block);
                case "unit_get": return new VariableExpression<object>(BlockXml.Id(block), BlockXml.Field(block, "NAME"));
                case "unit_entity_position": case "unit_position": return Position(block);
                case "unit_bool": case "unit_not": case "unit_compare": case "unit_logic": case "unit_object_near": case "unit_action_succeeded":
                    return ExpressionCompiler.Boolean(block);
                default: return ExpressionCompiler.Number(block);
            }
        }

        public static Expression<PositionValue> Position(XElement block)
        {
            string id = BlockXml.Id(block);
            switch (BlockXml.Type(block))
            {
                case "unit_entity_position": return new PositionExpression(id, Object(BlockXml.Value(block, "ENTITY")));
                case "unit_position": return new PositionExpression(id,
                    ExpressionCompiler.Number(BlockXml.Value(block, "X")), ExpressionCompiler.Number(BlockXml.Value(block, "Y")));
                case "unit_get": return new VariableExpression<PositionValue>(id, BlockXml.Field(block, "NAME"));
                default: throw new BlockCompilationException(block, "Ожидается позиция.");
            }
        }
    }
}
