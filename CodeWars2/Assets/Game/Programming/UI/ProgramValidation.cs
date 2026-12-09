using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model;

namespace Sprint2.Programming
{
    public sealed class ProgramValidation
    {
        private string[] snapshots;
        public RobotProgram[] Programs { get; private set; }
        public CompilationError[] Errors { get; private set; }
        internal ProgramBlockTypes[] Types { get; private set; }

        public void Update(string[] documents, int count)
        {
            if (snapshots == null || snapshots.Length != count)
            {
                snapshots = new string[count];
                Programs = new RobotProgram[count];
                Errors = new CompilationError[count];
                Types = new ProgramBlockTypes[count];
            }

            for (int i = 0; i < count; i++)
            {
                if (snapshots[i] == documents[i] && (Programs[i] != null || Errors[i] != null)) continue;
                snapshots[i] = documents[i];
                BlockProgramCompiler.TryCompile(documents[i], out Programs[i], out Errors[i], out Types[i]);
            }
        }

        public string Warning(int selected)
        {
            if (Errors == null) return null;
            if (selected >= 0 && selected < Errors.Length && Errors[selected] != null) return $"Программа {selected + 1}: {Errors[selected].Message}";
            for (int i = 0; i < Errors.Length; i++)
                if (Errors[i] != null) return $"Программа {i + 1}: {Errors[i].Message}";
            return null;
        }
    }
}
