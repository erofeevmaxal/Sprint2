using System.Collections.Generic;

namespace Sprint2.Programming
{
    internal sealed class ProgramEditHistory
    {
        private readonly Dictionary<int, List<string>> snapshots = new();

        internal void RemoveSlot(int slot, int count)
        {
            for (int i = slot; i < count - 1; i++)
            {
                if (snapshots.TryGetValue(i + 1, out var history)) snapshots[i] = history;
                else snapshots.Remove(i);
            }
            snapshots.Remove(count - 1);
        }

        internal void Clear() => snapshots.Clear();

        internal void Remember(int slot, string xml)
        {
            if (!snapshots.TryGetValue(slot, out var history)) snapshots.Add(slot, history = new List<string>());
            if (history.Count != 0 && history[^1] == xml) return;
            history.Add(xml);
            if (history.Count > 100) history.RemoveAt(0);
        }

        internal string Undo(int slot, string current)
        {
            Remember(slot, current);
            var history = snapshots[slot];
            if (history.Count <= 1) return null;
            history.RemoveAt(history.Count - 1);
            return history[^1];
        }
    }
}
