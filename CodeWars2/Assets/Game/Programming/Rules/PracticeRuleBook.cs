using System;
using Sprint2.Robots.Shooting;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    [Serializable]
    internal sealed class PracticeRuleBook : RuleBook
    {
        // Slot + 1; zero means that the player removed this particular starter.
        [SerializeField] private int[] robotSlots;

        internal void EnsureSquad()
        {
            int previous = robotSlots?.Length ?? 0;
            if (previous >= PracticeTactics.Kinds.Length) return;
            Array.Resize(ref robotSlots, PracticeTactics.Kinds.Length);
            for (int i = previous; i < robotSlots.Length; i++)
                AddTactic(PracticeTactics.Kinds[i]);
        }

        internal int SlotFor(RobotKind kind)
        {
            int id = (int)kind;
            int slot = id >= 0 && id < (robotSlots?.Length ?? 0) ? robotSlots[id] - 1 : -1;
            return slot >= 0 && slot < Programs.Count ? slot : -1;
        }

        internal RobotKind? KindFor(int slot)
        {
            if (slot < 0) return null;
            foreach (var kind in PracticeTactics.Kinds)
                if (SlotFor(kind) == slot) return kind;
            return null;
        }

        internal int AddTactic(RobotKind kind)
        {
            var slot = SlotFor(kind);
            if (slot >= 0) return slot;
            Programs.Add(PracticeTactics.Create(kind));
            robotSlots[(int)kind] = Programs.Count;
            return Programs.Count - 1;
        }

        internal void ForgetSlot(int slot)
        {
            for (int i = 0; i < robotSlots.Length; i++)
            {
                if (robotSlots[i] == slot + 1) robotSlots[i] = 0;
                else if (robotSlots[i] > slot + 1) robotSlots[i]--;
            }
        }
    }
}
