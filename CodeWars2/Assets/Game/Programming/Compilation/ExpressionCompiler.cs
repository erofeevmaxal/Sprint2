using System.Xml.Linq;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Compilation
{
    internal static class ExpressionCompiler
    {
        public static Expression<int> Number(XElement block)
        {
            string id = BlockXml.Id(block);

            switch (BlockXml.Type(block))
            {
                case "unit_distance": return new DistanceExpression(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")));
                case "unit_get": return new VariableExpression<int>(id, BlockXml.Field(block, "NAME"));
                case "unit_int":
                    return new LiteralExpression<int>(id, BlockXml.Integer(block, "VALUE"));
                case "unit_list_count":
                    return new ObjectListLengthExpression(id, ObjectExpressionCompiler.ObjectList(BlockXml.Value(block, "LIST")));

                case "unit_math":
                    ArithmeticOperator op;
                    switch (BlockXml.Field(block, "OP"))
                    {
                        case "ADD": op = ArithmeticOperator.Add; break;
                        case "SUB": op = ArithmeticOperator.Subtract; break;
                        case "MUL": op = ArithmeticOperator.Multiply; break;
                        case "DIV": op = ArithmeticOperator.Divide; break;
                        default: throw new BlockCompilationException(block, "Неизвестная арифметическая операция.");
                    }

                    return new ArithmeticExpression(id, op,
                        Number(BlockXml.Value(block, "A")), Number(BlockXml.Value(block, "B")));

                default:
                    if (WorldExpressionCompiler.Read(block) is Expression<int> number) return number;
                    throw new BlockCompilationException(block, "Ожидается поддерживаемое числовое выражение.");
            }
        }

        public static Expression<bool> Boolean(XElement block)
        {
            string id = BlockXml.Id(block);

            switch (BlockXml.Type(block))
            {
                case "unit_action_succeeded": return new ActionSucceededExpression(id);
                case "unit_get": return new VariableExpression<bool>(id, BlockXml.Field(block, "NAME"));
                case "unit_object_near": return new ObjectNearExpression(id,
                    ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")), Number(BlockXml.Value(block, "RADIUS")));
                case "unit_bool":
                    return new LiteralExpression<bool>(id, BlockXml.Flag(block, "VALUE"));

                case "unit_not":
                    return new NotExpression(id, Boolean(BlockXml.Value(block, "VALUE")));

                case "unit_compare":
                    var left = BlockXml.Value(block, "A");
                    var right = BlockXml.Value(block, "B");
                    ComparisonOperator comparison;
                    switch (BlockXml.Field(block, "OP"))
                    {
                        case "EQ":
                            var a = ObjectExpressionCompiler.Value(left);
                            var b = ObjectExpressionCompiler.Value(right);
                            return a is Expression<int> numberA && b is Expression<int> numberB
                                ? new ComparisonExpression(id, ComparisonOperator.Equal, numberA, numberB)
                                : new ValueEqualityExpression(id, a, b);
                        case "LT": comparison = ComparisonOperator.Less; break;
                        case "GT": comparison = ComparisonOperator.Greater; break;
                        default: throw new BlockCompilationException(block, "Неизвестная операция сравнения.");
                    }

                    return new ComparisonExpression(id, comparison, Number(left), Number(right));

                case "unit_logic":
                    LogicalOperator logical;
                    switch (BlockXml.Field(block, "OP"))
                    {
                        case "AND": logical = LogicalOperator.And; break;
                        case "OR": logical = LogicalOperator.Or; break;
                        default: throw new BlockCompilationException(block, "Неизвестная логическая операция.");
                    }

                    return new LogicalExpression(id, logical,
                        Boolean(BlockXml.Value(block, "A")), Boolean(BlockXml.Value(block, "B")));

                default:
                    if (WorldExpressionCompiler.Read(block) is Expression<bool> boolean) return boolean;
                    throw new BlockCompilationException(block, "Ожидается поддерживаемое логическое выражение.");
            }
        }
    }
}
