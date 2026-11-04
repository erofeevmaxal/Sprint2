namespace Sprint2.Programming.Model.Commands
{
    public sealed class VariableCommand : Command
    {
        public string Name { get; }
        public string DeclaredType { get; }
        public ProgramNode Value { get; }

        public VariableCommand(string source, string name, string declaredType, ProgramNode value) : base(source)
        {
            Name = name;
            DeclaredType = declaredType;
            Value = value;
        }
    }
}
