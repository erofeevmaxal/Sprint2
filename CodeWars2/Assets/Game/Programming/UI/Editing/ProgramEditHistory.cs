using System.Collections.Generic;

namespace Sprint2.Programming
{
    internal sealed class ProgramEditHistory
    {
        private readonly Dictionary<int, List<string>> snapshots = new();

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
