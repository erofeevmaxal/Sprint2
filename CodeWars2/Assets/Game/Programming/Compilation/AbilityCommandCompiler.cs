using System.Xml.Linq;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Compilation
{
    internal static class AbilityCommandCompiler
    {
        internal static AbilityCommand Compile(XElement block, AbilityAction action)
        {
            var target = action is AbilityAction.Dash or AbilityAction.BuildBarrier or AbilityAction.ActivateEquipment
                ? null : ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY"));
            var position = action is AbilityAction.BuildBarrier or AbilityAction.TurnMovable
                ? ObjectExpressionCompiler.Position(BlockXml.Value(block, "POSITION")) : null;

            return new AbilityCommand(BlockXml.Id(block), action, target, position);
        }
    }
}
