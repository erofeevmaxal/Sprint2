from pathlib import Path

root = Path(__file__).resolve().parents[3] / 'CodeWars2/Assets/Game'

def edit(path, old, new):
    file = root / path
    text = file.read_text(encoding='utf-8-sig')
    assert old in text, (path, old)
    file.write_text(text.replace(old, new), encoding='utf-8')

path = 'Programming/Compilation/CommandCompiler.cs'
edit(path, 'using System.Collections.Generic;', 'using System.Collections.Generic;\nusing System.Linq;')
edit(path, 'private readonly ProgramBlockTypes types;', '''private readonly ProgramBlockTypes types;
        private readonly Dictionary<string, XElement> procedures;
        private readonly HashSet<string> compilingProcedures = new();''')
edit(path, 'CommandCompiler(HashSet<string> stateNames, ProgramBlockTypes types)', 'CommandCompiler(HashSet<string> stateNames, ProgramBlockTypes types, XElement document)')
edit(path, 'this.types = types;', '''this.types = types;
            procedures = document.Elements().Where(b => BlockXml.Type(b) == "procedures_defnoreturn" && BlockXml.IsEnabled(b))
                .GroupBy(b => BlockXml.Field(b, "NAME")).ToDictionary(g => g.Key, g => g.First());''')
edit(path, 'case "unit_shoot":', '''case "procedures_callnoreturn":
                    string procedureName = BlockXml.Field(block, "NAME");
                    if (!procedures.TryGetValue(procedureName, out var definition))
                        throw new BlockCompilationException(block, $"Свой блок «{procedureName}» не найден.");
                    if (!compilingProcedures.Add(procedureName))
                        throw new BlockCompilationException(block, "Свой блок не может вызывать сам себя.");
                    var body = Sequence(definition, BlockXml.Connection(definition, "statement", "STACK"));
                    compilingProcedures.Remove(procedureName);
                    return body;
                case "unit_break": return new BreakCommand(id);
                case "unit_shoot":''')
edit(path, 'case "unit_push_object": return AbilityCommandCompiler.Compile(block, AbilityAction.Push);', '''case "unit_push_object":
                    return new TargetMovementCommand(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")), push: true);''')
edit(path, '''return new PointMovementCommand(id, PointMovement.Explore,
                        area: ObjectExpressionCompiler.Area(BlockXml.Value(block, "AREA")),
                        predicate: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")));''', '''return new ExploreCommand(id, ObjectExpressionCompiler.Area(BlockXml.Value(block, "AREA")),
                        ExpressionCompiler.Number(BlockXml.Value(block, "INTERVAL")),
                        Sequence(block, BlockXml.Connection(block, "statement", "BODY")));''')
edit(path, '''return new MoveToObjectCommand(id, ObjectExpressionCompiler.Object(BlockXml.Value(block, "ENTITY")),
                        ExpressionCompiler.Number(BlockXml.Value(block, "DISTANCE")), BlockXml.Type(block) == "unit_navigate_to_object");''', '''var stop = BlockXml.Connection(block, "value", "DISTANCE");
                    return new TargetMovementCommand(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "ENTITY")),
                        stop == null ? null : ExpressionCompiler.Number(stop), BlockXml.Type(block) == "unit_navigate_to_object");''')
edit(path, 'return new TurnCommand(id, BlockXml.Number(block, "DEGREES", false));', '''return new TurnCommand(id, BlockXml.Number(block, "DEGREES", false),
                        BlockXml.HasField(block, "MODE") && BlockXml.Field(block, "MODE") == "ABSOLUTE");''')
edit(path, 'new TurnToCommand(id, ObjectExpressionCompiler.Position(BlockXml.Value(block, "POSITION")))', 'new TurnToCommand(id, ObjectExpressionCompiler.Value(BlockXml.Value(block, "POSITION")))')
edit(path, 'case "unit_wait":', '''case "unit_wait":
                    if (BlockXml.HasField(block, "MODE"))
                        return BlockXml.Field(block, "MODE") == "CONDITION"
                            ? new WaitCommand(id, condition: ExpressionCompiler.Boolean(BlockXml.Value(block, "PREDICATE")))
                            : new WaitCommand(id, duration: ExpressionCompiler.Number(BlockXml.Value(block, "SECONDS_VALUE")));''')
edit('Programming/Compilation/BlockProgramCompiler.cs', 'new CommandCompiler(names, types)', 'new CommandCompiler(names, types, document)')
edit('Programming/Model/Commands/TurnToCommand.cs', 'Expression<PositionValue> target', 'ProgramNode target')
edit('Programming/Model/Commands/TurnToCommand.cs', 'Expression<PositionValue> Target', 'ProgramNode Target')
edit('Programming/Model/Commands/WaitCommand.cs', 'public Expression<bool> Condition { get; }', 'public Expression<bool> Condition { get; }\n        public Expression<int> Duration { get; }')
edit('Programming/Model/Commands/WaitCommand.cs', 'Expression<bool> condition = null)', 'Expression<bool> condition = null, Expression<int> duration = null)')
edit('Programming/Model/Commands/WaitCommand.cs', 'Condition = condition;', 'Condition = condition;\n            Duration = duration;')
path = 'Programming/Compilation/ShootingCommandCompiler.cs'
edit(path, 'string id = BlockXml.Id(block);', '''string id = BlockXml.Id(block);
            var rangeBlock = BlockXml.Connection(block, "value", "RANGE");
            var range = rangeBlock == null ? null : ExpressionCompiler.Number(rangeBlock);
            var targetBlock = BlockXml.Connection(block, "value", "TARGET");''')
edit(path, '''case "unit_shoot_target": return new ShootingCommand(id, ShootingAction.Shoot,
                    ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")));''', '''case "unit_shoot_target": return new ShootingCommand(id, ShootingAction.Shoot,
                    ObjectExpressionCompiler.Value(BlockXml.Value(block, "TARGET")), range: range);''')
edit(path, 'case "unit_start_shooting": return new ShootingCommand(id, ShootingAction.Start);', '''case "unit_start_shooting": return new ShootingCommand(id, ShootingAction.Start,
                    targetBlock == null ? null : ObjectExpressionCompiler.Value(targetBlock), range: range);''')
edit('Programming/Execution/Systems/ProgramShooting.cs', 'weapon.Target = Entity.Null;', '''weapon.Target = Entity.Null;
            if (command.Range != null)
            {
                weapon.RandomRange = false;
                weapon.Range = math.clamp(ProgramExpressionEvaluator.Number(command.Range, context), 1, weapon.MaximumRange);
            }''')
edit('Programming/Compilation/ObjectExpressionCompiler.cs', 'case "unit_nearest_object": return new ObjectExpression(id, ObjectQuery.Nearest);', '''case "unit_nearest_object":
                    var kind = BlockXml.Connection(block, "value", "KIND");
                    return new ObjectExpression(id, ObjectQuery.Nearest, predicate: kind == null ? null :
                        new ValueEqualityExpression(id, new WorldExpression<ObjectKind>(id, WorldValue.ObjectType,
                            new ObjectExpression(id, ObjectQuery.Candidate)), Value(kind)));''')
