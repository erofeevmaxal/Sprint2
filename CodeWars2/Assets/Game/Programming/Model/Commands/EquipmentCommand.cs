using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    internal sealed class EquipmentCommand : Command
    {
        internal readonly ObjectExpression Target;
        internal readonly bool AutoPickup;

        internal EquipmentCommand(string source, ObjectExpression target = null, bool autoPickup = false) : base(source)
        {
            Target = target;
            AutoPickup = autoPickup;
        }
    }
}
