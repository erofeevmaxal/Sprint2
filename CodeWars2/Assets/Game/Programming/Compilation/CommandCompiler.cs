using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Compilation
{
    internal sealed class CommandCompiler
    {
        private readonly HashSet<string> stateNames;
        private readonly ProgramBlockTypes types;
        private readonly Dictionary<string, XElement> procedures;
        private readonly HashSet<string> compilingProcedures = new();

        public CommandCompiler(HashSet<string> stateNames, ProgramBlockTypes types, XElement document)
        {
            this.stateNames = stateNames;
            this.types = types;
            procedures = document.Elements().Where(b => BlockXml.Type(b) == "procedures_defnoreturn" && BlockXml.IsEnabled(b))
                .GroupBy(b => BlockXml.Field(b, "NAME")).ToDictionary(g => g.Key, g => g.First());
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
                case "procedures_callnoreturn":
                    string procedureName = BlockXml.Field(block, "NAME");
                    if (!procedures.TryGetValue(procedureName, out var definition))
                        throw new BlockCompilationException(block, $"Свой блок «{procedureName}» не найден.");
                    if (!compilingProcedures.Add(procedureName))
                        throw new BlockCompilationException(block, "Свой блок не может вызывать сам себя.");
                    var body = Sequence(definition, BlockXml.Connection(definition, "statement", "STACK"));
                    compilingProcedures.Remove(procedureName);
                    return body;
                case "unit_break": return new BreakCommand(id);
                case "unit_shoot": case "unit_shoot_target":
                case "unit_start_shooting": case "unit_start_shooting_target":
                case "unit_stop_shooting": case "unit_shooting_range":
                    return ShootingCommandCompiler.Compile(block);
                case "unit_launch_cannon":
                    return new CannonCommand(id, ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")),
                        BlockXml.Flag(block, "ENABLED"));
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
                case "unit_build_barrier": return AbilityCommandCompiler.Compile(block, AbilityAction.BuildBarrier);
                case "unit_push_object":
                    return new TargetMovementCommand(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")), push: true);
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
                    return new ExploreCommand(id, ObjectExpressionCompiler.Area(BlockXml.Value(block, "AREA")),
                        ExpressionCompiler.Number(BlockXml.Value(block, "INTERVAL")),
                        Sequence(block, BlockXml.Connection(block, "statement", "BODY")));
                case "unit_chase":
                    return new MoveToObjectCommand(id, ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")),
                        new LiteralExpression<int>(id, 1), true, chase: true);
                case "unit_move_to_object": case "unit_navigate_to_object":
                    var stop = BlockXml.Connection(block, "value", "DISTANCE");
                    return new TargetMovementCommand(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "ENTITY")),
                        stop == null ? null : ExpressionCompiler.Number(stop), BlockXml.Type(block) == "unit_navigate_to_object");
                case "unit_move_seconds":
                    return new MoveCommand(id, MoveLimit.Seconds, BlockXml.Number(block, "SECONDS", true));

                case "unit_move_distance":
                    return new MoveCommand(id, MoveLimit.DistanceOrCollision, BlockXml.Number(block, "DISTANCE", true));

                case "unit_turn":
                    return new TurnCommand(id, BlockXml.Number(block, "DEGREES", false),
                        BlockXml.HasField(block, "MODE") && BlockXml.Field(block, "MODE") == "ABSOLUTE");

                case "unit_turn_to":
                    return new TurnToCommand(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "POSITION")));

                case "unit_take_paint":
                    var amount = BlockXml.Connection(block, "value", "AMOUNT");
                    return new TakePaintCommand(id, amount == null ? null : ExpressionCompiler.Number(BlockXml.Value(block, "AMOUNT")));
                case "unit_wait":
                    if (BlockXml.HasField(block, "MODE"))
                        return BlockXml.Field(block, "MODE") == "CONDITION"
                            ? new WaitCommand(id, condition: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")))
                            : new WaitCommand(id, duration: ExpressionCompiler.Number(BlockXml.Value(block, "SECONDS_VALUE")));
                    return new WaitCommand(id, BlockXml.HasField(block, "SECONDS") ? BlockXml.Number(block, "SECONDS", true) : 0.5f);
                case "unit_wait_until":
                    return new WaitCommand(id, condition: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")));
                case "unit_switch": return CompileSwitch(block);

                case "unit_repeat":
                    if (BlockXml.HasField(block, "MODE") && BlockXml.Field(block, "MODE") == "CONDITION")
                        return new WhileCommand(id, ExpressionCompiler.Boolean(BlockXml.Value(block, "CONDITION")),
                            Sequence(block, BlockXml.Connection(block, "statement", "BODY")));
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
