using System;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Execution
{
    public static class ProgramExpressionEvaluator
    {
        public static int Number(Expression<int> expression, IProgramEvaluationContext context = null)
        {
            if (expression is LiteralExpression<int> literal) return literal.Value;
            if (expression is DistanceExpression) return (int)context.Evaluate(expression);
            if (expression is VariableExpression<int> variable) return Read<int>(context, variable.Name, expression.SourceBlockId);
            if (expression is WorldExpression<int> world) return context.ReadWorld(world);
            if (expression is ObjectListLengthExpression length) return ((ObjectToken[])context.Evaluate(length.List)).Length;
            var arithmetic = (ArithmeticExpression)expression;
            int left = Number(arithmetic.Left, context);
            int right = Number(arithmetic.Right, context);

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

        public static bool Boolean(Expression<bool> expression, IProgramEvaluationContext context = null)
        {
            switch (expression)
            {
                case LiteralExpression<bool> literal: return literal.Value;
                case ActionSucceededExpression _: return context != null && context.LastActionSucceeded;
                case VariableExpression<bool> variable: return Read<bool>(context, variable.Name, expression.SourceBlockId);
                case WorldExpression<bool> world: return context.ReadWorld(world);
                case ValueEqualityExpression equality:
                    return Equals(context.Evaluate(equality.Left), context.Evaluate(equality.Right));
                case ObjectNearExpression near: return context != null && context.IsNear(near.Target, Number(near.Radius, context));
                case NotExpression not: return !Boolean(not.Operand, context);
                case LogicalExpression logical:
                    return logical.Operator == LogicalOperator.And
                        ? Boolean(logical.Left, context) && Boolean(logical.Right, context)
                        : Boolean(logical.Left, context) || Boolean(logical.Right, context);
                default:
                    var comparison = (ComparisonExpression)expression;
                    int left = Number(comparison.Left, context);
                    int right = Number(comparison.Right, context);
                    switch (comparison.Operator)
                    {
                        case ComparisonOperator.Equal: return left == right;
                        case ComparisonOperator.Less: return left < right;
                        default: return left > right;
                    }
            }
        }

        public static T Read<T>(IProgramEvaluationContext context, string name, string source)
        {
            object value = context?.ReadVariable(name);
            if (value is T typed) return typed;
            throw new ProgramEvaluationException(source, $"Переменная «{name}» не задана или имеет другой тип.");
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
