using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Execution
{
    public interface IProgramEvaluationContext
    {
        object ReadVariable(string name);
        bool IsNear(ObjectExpression target, float radius);
        bool LastActionSucceeded { get; }
    }
}
