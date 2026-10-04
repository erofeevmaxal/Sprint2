using UBlockly;

namespace Sprint2.Programming
{
    internal sealed partial class BlockProgramCompiler
    {
        private void Input(Block block, string name, ProgramType expected, int depth)
        {
            var actual = Expression(block.GetInputTargetBlock(name), depth + 1);
            if (actual != expected) throw Error($"Блок {block.Type}: ожидается {expected}, получен {actual}.");
        }

        private ProgramType Expression(Block block, int depth)
        {
            if (block == null) throw Error("Заполни пустые входы блоков.");
            if (depth > 32) throw Error("Максимум 32 уровня вложенности.");
            switch (block.Type)
            {
                case "unit_int":
                    if (!int.TryParse(block.GetFieldValue("VALUE"), out int number)) throw Error("Нужно целое число int.");
                    Emit(ProgramOp.Int, number);
                    return ProgramType.Int;
                case "unit_bool":
                    Emit(ProgramOp.Bool, block.GetFieldValue("VALUE") == "TRUE" ? 1 : 0);
                    return ProgramType.Bool;
                case "unit_relation":
                    Emit(ProgramOp.Relation, int.Parse(block.GetFieldValue("VALUE")));
                    return ProgramType.Relation;
                case "unit_self": Emit(ProgramOp.Self); return ProgramType.Entity;
                case "unit_get":
                    var variable = Variable(block);
                    Emit(ProgramOp.Load, variable.slot);
                    return variable.type;
                case "unit_position":
                    Input(block, "X", ProgramType.Int, depth);
                    Input(block, "Y", ProgramType.Int, depth);
                    Emit(ProgramOp.Position);
                    return ProgramType.Position;
                case "unit_coordinate":
                    Input(block, "POSITION", ProgramType.Position, depth);
                    Emit(block.GetFieldValue("AXIS") == "X" ? ProgramOp.PositionX : ProgramOp.PositionY);
                    return ProgramType.Int;
                case "unit_entity_position":
                    Input(block, "ENTITY", ProgramType.Entity, depth);
                    Emit(ProgramOp.EntityPosition);
                    return ProgramType.Position;
                case "unit_entity_type":
                    Input(block, "ENTITY", ProgramType.Entity, depth);
                    Emit(ProgramOp.EntityType);
                    return ProgramType.Relation;
                case "unit_nearby":
                    Input(block, "RADIUS", ProgramType.Int, depth);
                    Emit(ProgramOp.Nearby);
                    return ProgramType.EntityList;
                case "unit_list":
                    var element = ParseType(block);
                    if (element >= ProgramType.IntList) throw Error("Списки списков не поддерживаются.");
                    Emit(ProgramOp.NewList, (int)element);
                    return (ProgramType)((int)ProgramType.IntList + (int)element);
                case "unit_list_count":
                    RequireList(Expression(block.GetInputTargetBlock("LIST"), depth + 1));
                    Emit(ProgramOp.ListCount);
                    return ProgramType.Int;
                case "unit_list_get":
                    var list = Expression(block.GetInputTargetBlock("LIST"), depth + 1);
                    RequireList(list);
                    Input(block, "INDEX", ProgramType.Int, depth);
                    Emit(ProgramOp.ListGet);
                    return (ProgramType)((int)list - (int)ProgramType.IntList);
                case "unit_math":
                    Input(block, "A", ProgramType.Int, depth);
                    Input(block, "B", ProgramType.Int, depth);
                    string op = block.GetFieldValue("OP");
                    Emit(op == "ADD" ? ProgramOp.Add : op == "SUB" ? ProgramOp.Subtract :
                        op == "MUL" ? ProgramOp.Multiply : ProgramOp.Divide);
                    return ProgramType.Int;
                case "unit_compare":
                    var left = Expression(block.GetInputTargetBlock("A"), depth + 1);
                    Input(block, "B", left, depth);
                    string comparison = block.GetFieldValue("OP");
                    if (comparison != "EQ" && left != ProgramType.Int) throw Error("Больше/меньше применимо к int.");
                    Emit(comparison == "EQ" ? ProgramOp.Equal : comparison == "LT" ? ProgramOp.Less : ProgramOp.Greater);
                    return ProgramType.Bool;
                case "unit_logic":
                    Input(block, "A", ProgramType.Bool, depth);
                    Input(block, "B", ProgramType.Bool, depth);
                    Emit(block.GetFieldValue("OP") == "AND" ? ProgramOp.And : ProgramOp.Or);
                    return ProgramType.Bool;
                case "unit_not":
                    Input(block, "VALUE", ProgramType.Bool, depth);
                    Emit(ProgramOp.Not);
                    return ProgramType.Bool;
                default: throw Error("Неизвестный блок значения: " + block.Type);
            }
        }
    }
}
