using System;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Execution
{
    public static class ProgramExpressionEvaluator
    {
        public static int Number(Expression<int> expression)
        {
            if (expression is LiteralExpression<int> literal) return literal.Value;
            var arithmetic = (ArithmeticExpression)expression;
            int left = Number(arithmetic.Left);
            int right = Number(arithmetic.Right);

            switch (arithmetic.Operator)
            {
                case ArithmeticOperator.Add: return unchecked(left + right);
                case ArithmeticOperator.Subtract: return unchecked(left - right);
                case ArithmeticOperator.Multiply: return unchecked(left * right);
                default:
                    if (right == 0) throw new ProgramEvaluationException(expression.SourceBlockId, "Деление на ноль.");
                    if (left == int.MinValue && right == -1) return int.MinValue;
                    return left / right;
            }
        }

        public static bool Boolean(Expression<bool> expression)
        {
            switch (expression)
            {
                case LiteralExpression<bool> literal: return literal.Value;
                case NotExpression not: return !Boolean(not.Operand);
                case LogicalExpression logical:
                    return logical.Operator == LogicalOperator.And
                        ? Boolean(logical.Left) && Boolean(logical.Right)
                        : Boolean(logical.Left) || Boolean(logical.Right);
                default:
                    var comparison = (ComparisonExpression)expression;
                    int left = Number(comparison.Left);
                    int right = Number(comparison.Right);
                    switch (comparison.Operator)
                    {
                        case ComparisonOperator.Equal: return left == right;
                        case ComparisonOperator.Less: return left < right;
                        default: return left > right;
                    }
            }
        }
    }

    public sealed class ProgramEvaluationException : Exception
    {
        public string SourceBlockId { get; }

        public ProgramEvaluationException(string sourceBlockId, string message) : base(message)
        {
            SourceBlockId = sourceBlockId;
        }
    }
}
