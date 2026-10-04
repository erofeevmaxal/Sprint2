using System;
using System.Collections.Generic;
using UBlockly;

namespace Sprint2.Programming
{
    internal sealed partial class BlockProgramCompiler
    {
        private readonly List<ProgramInstruction> code = new List<ProgramInstruction>();
        private readonly Dictionary<string, (int slot, ProgramType type)> variables =
            new Dictionary<string, (int, ProgramType)>(StringComparer.Ordinal);
        private int nextVariable;

        public static string Compile(string xml)
        {
            var workspace = new Workspace();
            try
            {
                Xml.DomToWorkspace(Xml.TextToDom(xml), workspace);
                var roots = workspace.GetTopBlocks(false);
                if (roots.Count != 1 || roots[0].Type != "unit_start")
                    throw Error("Соедини все блоки с единственным блоком «Старт».");
                var compiler = new BlockProgramCompiler();
                compiler.Statements(roots[0].NextBlock, 0);
                return ProgramCodec.Encode(compiler.code);
            }
            finally { workspace.Dispose(); }
        }

        private int Emit(ProgramOp op, int argument = 0)
        {
            code.Add(new ProgramInstruction { Op = op, Argument = argument });
            return code.Count - 1;
        }

        private void Patch(int index) => code[index] = new ProgramInstruction
            { Op = code[index].Op, Argument = code.Count };

        private int Declare(string name, ProgramType type)
        {
            if (string.IsNullOrWhiteSpace(name)) throw Error("Укажи имя переменной.");
            if (variables.ContainsKey(name)) throw Error("Переменная уже объявлена: " + name);
            if (nextVariable == ProgramCodec.MaxVariables) throw Error("Максимум 64 переменные.");
            int slot = nextVariable++;
            variables.Add(name, (slot, type));
            return slot;
        }

        private (int slot, ProgramType type) Variable(Block block)
        {
            string name = block.GetFieldValue("NAME");
            if (!variables.TryGetValue(name, out var variable)) throw Error("Сначала создай переменную: " + name);
            return variable;
        }

        private void Body(Block block, string input, int depth)
        {
            var scope = new Dictionary<string, (int slot, ProgramType type)>(variables);
            Statements(block.GetInputTargetBlock(input), depth + 1);
            variables.Clear();
            foreach (var entry in scope) variables.Add(entry.Key, entry.Value);
        }

        private void Statements(Block block, int depth)
        {
            if (depth > 32) throw Error("Максимум 32 уровня вложенности.");
            while (block != null)
            {
                switch (block.Type)
                {
                    case "unit_forward": Emit(ProgramOp.Forward); break;
                    case "unit_turn": Emit(block.GetFieldValue("SIDE") == "L" ? ProgramOp.Left : ProgramOp.Right); break;
                    case "unit_wait": Emit(ProgramOp.Wait); break;
                    case "unit_turn_to": Input(block, "POSITION", ProgramType.Position, depth); Emit(ProgramOp.TurnTo); break;
                    case "unit_move": Input(block, "DIRECTION", ProgramType.Position, depth); Emit(ProgramOp.Move); break;
                    case "unit_create":
                    {
                        var type = ParseType(block);
                        Input(block, "VALUE", type, depth);
                        Emit(ProgramOp.Store, Declare(block.GetFieldValue("NAME"), type));
                        break;
                    }
                    case "unit_set":
                    {
                        var variable = Variable(block);
                        Input(block, "VALUE", variable.type, depth);
                        Emit(ProgramOp.Store, variable.slot);
                        break;
                    }
                    case "unit_if":
                    {
                        Input(block, "CONDITION", ProgramType.Bool, depth);
                        int jump = Emit(ProgramOp.JumpFalse);
                        Body(block, "BODY", depth);
                        int end = Emit(ProgramOp.Jump);
                        Patch(jump);
                        Body(block, "ELSE", depth);
                        Patch(end);
                        break;
                    }
                    case "unit_repeat":
                    {
                        if (!int.TryParse(block.GetFieldValue("COUNT"), out int count) || count < 1 || count > 64)
                            throw Error("Повторение: от 1 до 64 раз.");
                        Emit(ProgramOp.Int, count);
                        Emit(ProgramOp.Repeat);
                        int loop = Emit(ProgramOp.NextLoop);
                        Body(block, "BODY", depth);
                        Emit(ProgramOp.Jump, loop);
                        Patch(loop);
                        break;
                    }
                    case "unit_foreach":
                    {
                        ProgramType list = Expression(block.GetInputTargetBlock("LIST"), depth + 1);
                        RequireList(list);
                        string name = block.GetFieldValue("NAME");
                        int slot = Declare(name, (ProgramType)((int)list - (int)ProgramType.IntList));
                        Emit(ProgramOp.ForEach, slot);
                        int loop = Emit(ProgramOp.NextLoop);
                        Body(block, "BODY", depth);
                        Emit(ProgramOp.Jump, loop);
                        Patch(loop);
                        variables.Remove(name);
                        break;
                    }
                    case "unit_list_add":
                    {
                        var list = Expression(block.GetInputTargetBlock("LIST"), depth + 1);
                        RequireList(list);
                        Input(block, "VALUE", (ProgramType)((int)list - (int)ProgramType.IntList), depth);
                        Emit(ProgramOp.ListAdd);
                        break;
                    }
                    case "unit_list_remove":
                        RequireList(Expression(block.GetInputTargetBlock("LIST"), depth + 1));
                        Input(block, "INDEX", ProgramType.Int, depth);
                        Emit(ProgramOp.ListRemove);
                        break;
                    default: throw Error("Неизвестный блок команды: " + block.Type);
                }
                block = block.NextBlock;
            }
        }

        private static ProgramType ParseType(Block block)
        {
            if (!Enum.TryParse(block.GetFieldValue("TYPE"), out ProgramType type)) throw Error("Неизвестный тип.");
            return type;
        }

        private static void RequireList(ProgramType type)
        {
            if (type < ProgramType.IntList) throw Error("Здесь нужен список.");
        }

        private static InvalidOperationException Error(string message) => new InvalidOperationException(message);
    }
}
