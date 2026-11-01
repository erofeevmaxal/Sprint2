namespace Sprint2.Programming.Model.Commands
{
    public sealed class ChangeStateCommand : Command
    {
        public string TargetStateName { get; }

        public ChangeStateCommand(string sourceBlockId, string targetStateName) : base(sourceBlockId)
        {
            TargetStateName = targetStateName;
        }
    }
}
