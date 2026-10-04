using System;
using System.Collections.Generic;

namespace Sprint2.Programming
{
    public static class ProgramCodec
    {
        // Three programs fit together in the existing 4096-byte RPC.
        public const int MaxInstructions = 192;
        public const int MaxVariables = 64;
        private const string Prefix = "P1:";

        public static string Encode(List<ProgramInstruction> instructions)
        {
            if (instructions.Count > MaxInstructions)
                throw new InvalidOperationException("Максимум 192 инструкции на кубик. Упрости программу.");

            var bytes = new byte[instructions.Count * 5];
            for (int i = 0; i < instructions.Count; i++)
            {
                bytes[i * 5] = (byte)instructions[i].Op;
                int value = instructions[i].Argument;
                for (int b = 0; b < 4; b++) bytes[i * 5 + b + 1] = (byte)(value >> (b * 8));
            }
            return Prefix + Convert.ToBase64String(bytes);
        }

        public static bool TryDecode(string code, out ProgramInstruction[] instructions)
        {
            instructions = null;
            if (!code.StartsWith(Prefix, StringComparison.Ordinal))
            {
                if (code.Length > 256) return false;
                var legacy = new List<ProgramInstruction>();
                foreach (char command in code)
                {
                    ProgramOp op;
                    switch (command)
                    {
                        case 'F': op = ProgramOp.Forward; break;
                        case 'L': op = ProgramOp.Left; break;
                        case 'R': op = ProgramOp.Right; break;
                        case 'W': op = ProgramOp.Wait; break;
                        default: return false;
                    }
                    legacy.Add(new ProgramInstruction { Op = op });
                }
                instructions = legacy.ToArray();
                return true;
            }

            if (code.Length > 1283) return false;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(code.Substring(Prefix.Length)); }
            catch (FormatException) { return false; }
            if (bytes.Length % 5 != 0 || bytes.Length / 5 > MaxInstructions) return false;
            instructions = new ProgramInstruction[bytes.Length / 5];
            for (int i = 0; i < instructions.Length; i++)
            {
                var op = (ProgramOp)bytes[i * 5];
                int arg = 0;
                for (int b = 0; b < 4; b++) arg |= bytes[i * 5 + b + 1] << (b * 8);
                if (op > ProgramOp.Move) return false;
                if ((op == ProgramOp.Jump || op == ProgramOp.JumpFalse || op == ProgramOp.NextLoop) &&
                    (arg < 0 || arg > instructions.Length)) return false;
                if ((op == ProgramOp.Load || op == ProgramOp.Store || op == ProgramOp.ForEach) &&
                    (arg < 0 || arg >= MaxVariables)) return false;
                if (op == ProgramOp.NewList && (arg < 0 || arg > (int)ProgramType.Relation)) return false;
                instructions[i] = new ProgramInstruction { Op = op, Argument = arg };
            }
            return true;
        }
    }
}
