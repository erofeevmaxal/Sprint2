using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public enum AbilityAction
    {
        ActivateMovable,
        TurnMovable,
        DeactivateMovable,
        BuildBarrier,
        Push,
        Dash,
        ActivateEquipment
    }

    public sealed class AbilityCommand : Command
    {
        public AbilityAction Action { get; }
        public ObjectExpression Target { get; }
        public Expression<PositionValue> Position { get; }

        public AbilityCommand(string source, AbilityAction action, ObjectExpression target = null,
            Expression<PositionValue> position = null) : base(source)
        {
            Action = action;
            Target = target;
            Position = position;
        }
    }
}
