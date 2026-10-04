using Unity.Mathematics;

namespace Sprint2.Programming
{
    internal partial struct ProgramMachine
    {
        private ProgramValue PopList()
        {
            var value = Pop();
            if (!value.IsList || value.Number <= 0 || value.Number > run.NextList) Fail("Ожидается список.");
            return value;
        }

        private ProgramValue NewList(ProgramType element)
        {
            if (run.NextList >= 4096) Fail("Превышен лимит списков за раунд.");
            return new ProgramValue { Type = (ProgramType)((int)ProgramType.IntList + (int)element), Number = ++run.NextList };
        }

        private void AddItem(int list, ProgramValue value)
        {
            if (items.Length >= 4096) Fail("Максимум 4096 элементов списков на кубик.");
            items.Add(new ProgramListItem { List = list, Value = value });
        }

        private int Count(int list)
        {
            int count = 0;
            foreach (var item in items) if (item.List == list) count++;
            return count;
        }

        private int ItemIndex(int list, int index)
        {
            if (index >= 0)
                for (int i = 0; i < items.Length; i++)
                    if (items[i].List == list && index-- == 0) return i;
            Fail("Индекс за пределами списка (нумерация с 0).");
            return -1;
        }

        private void Nearby()
        {
            int radius = Pop(ProgramType.Int).Number;
            var list = NewList(ProgramType.Entity);
            var center = Cell(self).Coordinates;
            foreach (var entity in entities)
            {
                if (entity == self) continue;
                int2 delta = math.abs(Cell(entity).Coordinates - center);
                if (delta.x + delta.y <= radius) AddItem(list.Number, ProgramValue.Reference(entity));
            }
            Push(list);
        }

        private void AddLoop(ProgramLoop loop)
        {
            if (loops.Length >= 32) Fail("Максимум 32 вложенных цикла.");
            loops.Add(loop);
        }

        private void BeginForEach(int variable)
        {
            var source = PopList();
            var snapshot = NewList((ProgramType)((int)source.Type - (int)ProgramType.IntList));
            int length = items.Length;
            for (int i = 0; i < length; i++)
                if (items[i].List == source.Number) AddItem(snapshot.Number, items[i].Value);
            AddLoop(new ProgramLoop { List = snapshot.Number, Count = Count(snapshot.Number), Variable = variable });
        }

        private void NextLoop(int end)
        {
            if (loops.Length == 0) Fail("Нет активного цикла.");
            int top = loops.Length - 1;
            var loop = loops[top];
            if (loop.Index >= loop.Count)
            {
                if (loop.Variable >= 0)
                    for (int i = items.Length - 1; i >= 0; i--)
                        if (items[i].List == loop.List) items.RemoveAt(i);
                loops.RemoveAt(top);
                run.Cursor = end;
                return;
            }
            if (loop.Variable >= 0)
                variables[loop.Variable] = new ProgramVariable { Value = items[ItemIndex(loop.List, loop.Index)].Value };
            loop.Index++;
            loops[top] = loop;
        }
    }
}
