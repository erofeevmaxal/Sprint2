using System.Collections.Generic;
using System.Xml.Linq;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Compilation
{
    internal sealed class CommandCompiler
    {
        private readonly HashSet<string> stateNames;
        private readonly ProgramBlockTypes types;

        public CommandCompiler(HashSet<string> stateNames, ProgramBlockTypes types)
        {
            this.stateNames = stateNames;
            this.types = types;
        }

        public SequenceCommand Sequence(XElement owner, XElement first)
        {
            var commands = new List<Command>();

            for (var block = first; block != null; block = BlockXml.Connection(block, "next"))
            {
                if (BlockXml.IsEnabled(block))
                    commands.Add(Compile(block));
            }

            return new SequenceCommand(BlockXml.Id(owner), commands);
        }

        private Command Compile(XElement block)
        {
            string id = BlockXml.Id(block);

            switch (BlockXml.Type(block))
            {
                case "unit_create":
                    var value = ObjectExpressionCompiler.Value(BlockXml.Value(block, "VALUE"));
                    string type = ProgramBlockTypes.DisplayType(types.InitializerType(block));
                    if (type is not ("Entity" or "Object" or "Int" or "Bool" or "Position" or "Area"
                        or "ObjectList" or "Team" or "ObjectKind" or "AbilityKind" or "BuildingKind"))
                        throw new BlockCompilationException(block, "Не удалось определить тип переменной по значению.");
                    return new VariableCommand(id, BlockXml.Field(block, "NAME"), type, value);
                case "unit_set":
                    return new VariableCommand(id, BlockXml.Field(block, "NAME"), null,
                        ObjectExpressionCompiler.Value(BlockXml.Value(block, "VALUE")));
                case "unit_launch_object": case "unit_launch_nearest":
                    throw new BlockCompilationException(block, "Запуск кружка удалён. Замени его одной из команд подвижного объекта.");
                case "unit_activate_movable": return AbilityCommandCompiler.Compile(block, AbilityAction.ActivateMovable);
                case "unit_turn_movable": return AbilityCommandCompiler.Compile(block, AbilityAction.TurnMovable);
                case "unit_deactivate_movable": return AbilityCommandCompiler.Compile(block, AbilityAction.DeactivateMovable);
                case "unit_build_barrier": return AbilityCommandCompiler.Compile(block, AbilityAction.BuildBarrier);
                case "unit_push_object": return AbilityCommandCompiler.Compile(block, AbilityAction.Push);
                case "unit_dash": return AbilityCommandCompiler.Compile(block, AbilityAction.Dash);
                case "unit_activate_ability": return AbilityCommandCompiler.Compile(block, AbilityAction.ActivateEquipment);
                case "unit_change_ability":
                    return new EquipmentCommand(id, ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")));
                case "unit_auto_ability":
                    return new EquipmentCommand(id, autoPickup: BlockXml.Flag(block, "ENABLED"));
                case "unit_move_to_point":
                    return new PointMovementCommand(id, PointMovement.Move,
                        point: ObjectExpressionCompiler.Position(BlockXml.Value(block, "POSITION")));
                case "unit_flee":
                    return new PointMovementCommand(id, PointMovement.Flee,
                        point: ObjectExpressionCompiler.Position(BlockXml.Value(block, "POSITION")),
                        predicate: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")));
                case "unit_explore":
                    return new PointMovementCommand(id, PointMovement.Explore,
                        area: ObjectExpressionCompiler.Area(BlockXml.Value(block, "AREA")),
                        predicate: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")));
                case "unit_chase":
                    return new MoveToObjectCommand(id, ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")),
                        new LiteralExpression<int>(id, 1), true, chase: true);
                case "unit_move_to_object": case "unit_navigate_to_object":
                    return new MoveToObjectCommand(id, ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")),
                        ExpressionCompiler.Number(BlockXml.Value(block, "DISTANCE")), BlockXml.Type(block) == "unit_navigate_to_object");
                case "unit_move_seconds":
                    return new MoveCommand(id, MoveLimit.Seconds, BlockXml.Number(block, "SECONDS", true));

                case "unit_move_distance":
                    return new MoveCommand(id, MoveLimit.DistanceOrCollision, BlockXml.Number(block, "DISTANCE", true));

                case "unit_turn":
                    return new TurnCommand(id, BlockXml.Number(block, "DEGREES", false));

                case "unit_turn_to":
                    return new TurnToCommand(id, ObjectExpressionCompiler.Position(BlockXml.Value(block, "POSITION")));

                case "unit_take_paint":
                    var amount = BlockXml.Connection(block, "value", "AMOUNT");
                    return new TakePaintCommand(id, amount == null ? null : ExpressionCompiler.Number(BlockXml.Value(block, "AMOUNT")));
                case "unit_wait":
                    return new WaitCommand(id, BlockXml.HasField(block, "SECONDS") ? BlockXml.Number(block, "SECONDS", true) : 0.5f);
                case "unit_wait_until":
                    return new WaitCommand(id, condition: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")));
                case "unit_switch": return CompileSwitch(block);

                case "unit_repeat":
                    return new RepeatCommand(id, BlockXml.Integer(block, "COUNT", 1, 64),
                        Sequence(block, BlockXml.Connection(block, "statement", "BODY")));

                case "unit_if":
                    return new IfCommand(id, ExpressionCompiler.Boolean(BlockXml.Value(block, "CONDITION")),
                        Sequence(block, BlockXml.Connection(block, "statement", "BODY")),
                        Sequence(block, BlockXml.Connection(block, "statement", "ELSE")));

                case "unit_change_state":
                    string target = BlockXml.Field(block, "STATE");
                    if (!stateNames.Contains(target))
                        throw new BlockCompilationException(block, $"Состояние «{target}» не найдено.");

                    return new ChangeStateCommand(id, target);

                default:
                    throw new BlockCompilationException(block, $"Блок «{BlockXml.Type(block)}» пока не поддерживается компилятором.");
            }
        }

        private SwitchCommand CompileSwitch(XElement block)
        {
            var cases = new List<SwitchCommand.Case>();
            for (var item = BlockXml.Connection(block, "statement", "CASES"); item != null; item = BlockXml.Connection(item, "next"))
            {
                if (!BlockXml.IsEnabled(item)) continue;
                if (BlockXml.Type(item) != "unit_case") throw new BlockCompilationException(item, "В switch ожидается блок «Когда».");

                var value = ObjectExpressionCompiler.Value(BlockXml.Value(item, "VALUE"));
                cases.Add(new SwitchCommand.Case(value, Sequence(item, BlockXml.Connection(item, "statement", "BODY"))));
            }
            return new SwitchCommand(BlockXml.Id(block), ObjectExpressionCompiler.Value(BlockXml.Value(block, "VALUE")), cases,
                Sequence(block, BlockXml.Connection(block, "statement", "DEFAULT")));
        }
    }
}
