using System.Xml.Linq;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Compilation
{
    internal static class ShootingCommandCompiler
    {
        public static ShootingCommand Compile(XElement block)
        {
            string id = BlockXml.Id(block);
            var rangeBlock = BlockXml.Connection(block, "value", "RANGE");
            var range = rangeBlock == null ? null : ExpressionCompiler.Number(rangeBlock);
            var targetBlock = BlockXml.Connection(block, "value", "TARGET");
            switch (BlockXml.Type(block))
            {
                case "unit_shoot": return new ShootingCommand(id, ShootingAction.Shoot);
                case "unit_shoot_target": return new ShootingCommand(id, ShootingAction.Shoot,
                    ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")), range: range);
                case "unit_start_shooting": return new ShootingCommand(id, ShootingAction.Start,
                    targetBlock == null ? null : ObjectExpressionCompiler.Value(targetBlock), range: range);
                case "unit_start_shooting_target": return new ShootingCommand(id, ShootingAction.Start,
                    ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")));
                case "unit_stop_shooting": return new ShootingCommand(id, ShootingAction.Stop);
                default:
                    bool random = BlockXml.Flag(block, "RANDOM");
                    return new ShootingCommand(id, ShootingAction.SetRange,
                        range: random ? null : ExpressionCompiler.Number(BlockXml.Value(block, "RANGE")), randomRange: random);
            }
        }
    }
}
