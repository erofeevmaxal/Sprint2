namespace Sprint2.Programming.Model.Commands
{
    public enum MoveLimit
    {
        Seconds,
        DistanceOrCollision,
        Distance,
        UntilCollision,
        WhileCondition
    }

    public sealed class MoveCommand : Command
    {
        public MoveLimit Limit { get; }
        public float Amount { get; }

        public MoveCommand(string sourceBlockId, MoveLimit limit, float amount) : base(sourceBlockId)
        {
            Limit = limit;
            Amount = amount;
        }
    }
}
