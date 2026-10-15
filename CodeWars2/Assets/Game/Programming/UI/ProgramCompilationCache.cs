namespace Sprint2.Programming
{
    internal sealed class ProgramCompilationCache
    {
        private readonly string[] sources = new string[3];
        private readonly string[] codes = new string[3];

        public string[] Compile(string[] programs)
        {
            for (int i = 0; i < programs.Length; i++)
            {
                if (sources[i] == programs[i]) continue;
                string code = BlockProgramCompiler.Compile(programs[i]);
                sources[i] = programs[i];
                codes[i] = code;
            }
            return codes;
        }
    }
}
