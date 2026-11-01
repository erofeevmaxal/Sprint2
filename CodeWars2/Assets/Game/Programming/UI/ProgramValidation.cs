using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model;

namespace Sprint2.Programming
{
    public sealed class ProgramValidation
    {
        private string[] snapshots;
        public RobotProgram[] Programs { get; private set; }
        public CompilationError[] Errors { get; private set; }

        public void Update(string[] documents, int count)
        {
            if (snapshots == null || snapshots.Length != count)
            {
                snapshots = new string[count];
                Programs = new RobotProgram[count];
                Errors = new CompilationError[count];
            }

            for (int i = 0; i < count; i++)
            {
                if (snapshots[i] == documents[i]) continue;
                snapshots[i] = documents[i];
                BlockProgramCompiler.TryCompile(documents[i], out Programs[i], out Errors[i]);
            }
        }

        public string Warning()
        {
            if (Errors == null) return null;
            for (int i = 0; i < Errors.Length; i++)
                if (Errors[i] != null) return $"Робот {i + 1}: {Errors[i].Message}";
            return null;
        }
    }
}
