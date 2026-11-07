using System;
using System.Collections.Generic;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Execution
{
    internal sealed class ProgramRequestState
    {
        internal PlayerRequestKind Pending;
        internal uint Sequence;
        internal double ReadyAt;
        private Command owner;
        private readonly Dictionary<ProgramNode, object> responses = new Dictionary<ProgramNode, object>();

        internal void Begin(Command command)
        {
            if (owner == command) return;
            ClearInstruction();
            owner = command;
        }

        internal void ClearInstruction()
        {
            owner = null;
            Pending = PlayerRequestKind.None;
            responses.Clear();
        }

        internal void Reset()
        {
            ClearInstruction();
            ReadyAt = 0;
            Sequence++;
        }

        internal object Read(ProgramNode expression, PlayerRequestKind kind, double now, float cooldown,
            PlayerProgramInput input, Func<PlayerProgramInput, object> answer)
        {
            if (responses.TryGetValue(expression, out var cached)) return cached;

            if (now >= ReadyAt && Pending == PlayerRequestKind.None)
            {
                Pending = kind;
                Sequence++;
            }
            if (Pending == kind && input.Kind == kind && input.Sequence == Sequence)
            {
                var result = answer(input);
                if (result != null)
                {
                    responses[expression] = result;
                    Pending = PlayerRequestKind.None;
                    ReadyAt = now + cooldown;
                    return result;
                }
            }
            throw new PlayerRequestPending();
        }
    }

    internal sealed class PlayerRequestPending : Exception { }
}
