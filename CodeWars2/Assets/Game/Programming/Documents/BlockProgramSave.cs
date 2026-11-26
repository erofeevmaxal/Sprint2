using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Sprint2.Programming
{
    [Serializable]
    internal sealed class BlockProgramSave
    {
        public const string Empty = "<xml><block type=\"unit_state\" x=\"30\" y=\"-30\">"
            + "<field name=\"NAME\">start</field>"
            + "<field name=\"INITIAL\">TRUE</field>"
            + "<field name=\"DEFAULT\">FALSE</field></block>"
            + "<block type=\"unit_state\" x=\"350\" y=\"-30\">"
            + "<field name=\"NAME\">update</field>"
            + "<field name=\"INITIAL\">FALSE</field>"
            + "<field name=\"DEFAULT\">TRUE</field></block></xml>";

        public int version = 3;
        public string[] programs = { Empty, Empty };
        public string[] names = Array.Empty<string>();

        internal void EnsureCount(int count)
        {
            int previous = programs.Length;
            if (previous >= count) return;
            Array.Resize(ref programs, count);
            for (int i = previous; i < count; i++) programs[i] = Empty;
        }

        internal void RemoveAt(int slot)
        {
            Array.Copy(programs, slot + 1, programs, slot, programs.Length - slot - 1);
            Array.Resize(ref programs, programs.Length - 1);
            if (slot >= names.Length) return;

            Array.Copy(names, slot + 1, names, slot, names.Length - slot - 1);
            Array.Resize(ref names, names.Length - 1);
        }

        public static BlockProgramSave Read(string json)
        {
            if (string.IsNullOrEmpty(json) || json == "null")
                return new BlockProgramSave();

            if ((int?)JObject.Parse(json)["version"] != 3)
                throw new InvalidOperationException("Нужна программа нового формата с состояниями.");

            var save = JsonUtility.FromJson<BlockProgramSave>(json);
            save.names ??= Array.Empty<string>();
            for (int i = 0; i < save.programs.Length; i++)
                save.programs[i] = RetiredBlockCleanup.Update(save.programs[i]);
            return save;
        }
    }
}
