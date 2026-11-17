using System.Xml.Linq;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Compilation
{
    internal static class ShootingCommandCompiler
    {
        public static ShootingCommand Compile(XElement block)
        {
            string id = BlockXml.Id(block);
            switch (BlockXml.Type(block))
            {
                case "unit_shoot": return new ShootingCommand(id, ShootingAction.Shoot);
                case "unit_shoot_target": return new ShootingCommand(id, ShootingAction.Shoot,
                    ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")));
                case "unit_start_shooting": return new ShootingCommand(id, ShootingAction.Start);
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
