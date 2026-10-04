using System;
using Sprint2.Programming.Commands;
using Sprint2.Units;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming
{
    internal partial struct ProgramMachine
    {
        private EntityManager manager;
        private Entity self;
        private NativeArray<Entity> entities;
        private float step;
        private DynamicBuffer<ProgramStack> stack;
        private DynamicBuffer<ProgramVariable> variables;
        private DynamicBuffer<ProgramListItem> items;
        private DynamicBuffer<ProgramLoop> loops;
        private ProgramExecution run;

        public static void Execute(EntityManager manager, Entity self, NativeArray<Entity> entities, float step, int round)
        {
            var vm = new ProgramMachine
            {
                manager = manager, self = self, entities = entities, step = step,
                stack = manager.GetBuffer<ProgramStack>(self), variables = manager.GetBuffer<ProgramVariable>(self),
                items = manager.GetBuffer<ProgramListItem>(self), loops = manager.GetBuffer<ProgramLoop>(self),
                run = manager.GetComponentData<ProgramExecution>(self)
            };
            if (vm.run.Round != round)
            {
                vm.run = new ProgramExecution { Round = round };
                vm.stack.Clear();
                vm.variables.Clear();
                vm.variables.Resize(ProgramCodec.MaxVariables, NativeArrayOptions.ClearMemory);
                vm.items.Clear();
                vm.loops.Clear();
            }
            if (vm.run.Halted || manager.GetComponentData<UnitMotion>(self).Active) return;

            var code = manager.GetBuffer<ProgramInstruction>(self);
            try
            {
                // Bound pure calculations per frame; actions yield until their motion finishes.
                for (int budget = 0; budget < 256 && vm.run.Cursor < code.Length; budget++)
                {
                    var instruction = code[vm.run.Cursor++];
                    if (vm.Instruction(instruction)) break;
                }
            }
            catch (ProgramRuntimeException error)
            {
                vm.run.Halted = true;
                UnityEngine.Debug.LogWarning($"Программа кубика остановлена: {error.Message}");
            }
            manager.SetComponentData(self, vm.run);
        }

        private bool Instruction(ProgramInstruction instruction)
        {
            int arg = instruction.Argument;
            switch (instruction.Op)
            {
                case ProgramOp.Int: Push(ProgramValue.Integer(arg)); break;
                case ProgramOp.Bool: Push(ProgramValue.Boolean(arg != 0)); break;
                case ProgramOp.Relation: Push(new ProgramValue { Type = ProgramType.Relation, Number = arg }); break;
                case ProgramOp.Self: Push(ProgramValue.Reference(self)); break;
                case ProgramOp.Position:
                    int y = Pop(ProgramType.Int).Number;
                    Push(ProgramValue.Cell(Pop(ProgramType.Int).Number, y));
                    break;
                case ProgramOp.PositionX: Push(ProgramValue.Integer(Pop(ProgramType.Position).Position.X)); break;
                case ProgramOp.PositionY: Push(ProgramValue.Integer(Pop(ProgramType.Position).Position.Y)); break;
                case ProgramOp.EntityPosition:
                    var position = Cell(PopEntity());
                    Push(ProgramValue.Cell(position.X, position.Y));
                    break;
                case ProgramOp.EntityType:
                    int owner = manager.GetComponentData<UnitState>(PopEntity()).Owner;
                    int myOwner = manager.GetComponentData<UnitState>(self).Owner;
                    Push(new ProgramValue { Type = ProgramType.Relation, Number = (int)(owner == 0 ?
                        EntityRelation.Neutral : owner == myOwner ? EntityRelation.My : EntityRelation.Enemy) });
                    break;
                case ProgramOp.Nearby: Nearby(); break;
                case ProgramOp.Load: Push(variables[arg].Value); break;
                case ProgramOp.Store: variables[arg] = new ProgramVariable { Value = Pop() }; break;
                case ProgramOp.Add: case ProgramOp.Subtract: case ProgramOp.Multiply: case ProgramOp.Divide:
                case ProgramOp.Less: case ProgramOp.Greater: Arithmetic(instruction.Op); break;
                case ProgramOp.Equal:
                    var b = Pop();
                    var a = Pop(b.Type);
                    Push(ProgramValue.Boolean(a.Type == ProgramType.Entity ? a.Entity == b.Entity :
                        a.Type == ProgramType.Position ? math.all(a.Position.Coordinates == b.Position.Coordinates) : a.Number == b.Number));
                    break;
                case ProgramOp.And: case ProgramOp.Or:
                    bool right = Pop(ProgramType.Bool).Number != 0;
                    bool left = Pop(ProgramType.Bool).Number != 0;
                    Push(ProgramValue.Boolean(instruction.Op == ProgramOp.And ? left && right : left || right));
                    break;
                case ProgramOp.Not: Push(ProgramValue.Boolean(Pop(ProgramType.Bool).Number == 0)); break;
                case ProgramOp.NewList: Push(NewList((ProgramType)arg)); break;
                case ProgramOp.ListAdd:
                    var value = Pop();
                    var list = PopList();
                    if ((int)list.Type - (int)ProgramType.IntList != (int)value.Type) Fail("Неверный тип элемента списка.");
                    AddItem(list.Number, value);
                    break;
                case ProgramOp.ListCount: Push(ProgramValue.Integer(Count(PopList().Number))); break;
                case ProgramOp.ListGet: case ProgramOp.ListRemove:
                    int index = Pop(ProgramType.Int).Number;
                    int item = ItemIndex(PopList().Number, index);
                    if (instruction.Op == ProgramOp.ListGet) Push(items[item].Value);
                    else items.RemoveAt(item);
                    break;
                case ProgramOp.Jump: run.Cursor = arg; break;
                case ProgramOp.JumpFalse: if (Pop(ProgramType.Bool).Number == 0) run.Cursor = arg; break;
                case ProgramOp.Repeat:
                    AddLoop(new ProgramLoop { Count = math.clamp(Pop(ProgramType.Int).Number, 0, 64), Variable = -1 });
                    break;
                case ProgramOp.ForEach: BeginForEach(arg); break;
                case ProgramOp.NextLoop: NextLoop(arg); break;
                default:
                    ExecuteAction(instruction.Op);
                    return true;
            }
            return false;
        }

        private void Push(ProgramValue value)
        {
            if (stack.Length >= 256) Fail("Переполнение стека.");
            stack.Add(new ProgramStack { Value = value });
        }

        private ProgramValue Pop()
        {
            if (stack.Length == 0) Fail("Нет значения для операции.");
            var value = stack[stack.Length - 1].Value;
            stack.RemoveAt(stack.Length - 1);
            return value;
        }

        private ProgramValue Pop(ProgramType type)
        {
            var value = Pop();
            if (value.Type != type) Fail("Неверный тип значения.");
            return value;
        }

        private Entity PopEntity()
        {
            var entity = Pop(ProgramType.Entity).Entity;
            if (!manager.HasComponent<UnitState>(entity) || !manager.HasComponent<LocalTransform>(entity))
                Fail("Сущность больше не существует.");
            return entity;
        }

        private GridPosition Cell(Entity entity) => GridCoordinates.FromWorld(
            manager.GetComponentData<LocalTransform>(entity).Position, step);

        private void Arithmetic(ProgramOp op)
        {
            int b = Pop(ProgramType.Int).Number;
            int a = Pop(ProgramType.Int).Number;
            if (op == ProgramOp.Less || op == ProgramOp.Greater)
                Push(ProgramValue.Boolean(op == ProgramOp.Less ? a < b : a > b));
            else
            {
                if (op == ProgramOp.Divide && (b == 0 || (a == int.MinValue && b == -1))) Fail("Недопустимое деление.");
                Push(ProgramValue.Integer(op == ProgramOp.Add ? unchecked(a + b) : op == ProgramOp.Subtract ? unchecked(a - b) :
                    op == ProgramOp.Multiply ? unchecked(a * b) : a / b));
            }
        }

        private static void Fail(string message) => throw new ProgramRuntimeException(message);
        private sealed class ProgramRuntimeException : Exception
        {
            public ProgramRuntimeException(string message) : base(message) { }
        }
    }
}
