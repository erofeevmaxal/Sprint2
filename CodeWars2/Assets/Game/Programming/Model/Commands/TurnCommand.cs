namespace Sprint2.Programming.Model.Commands
{
    public sealed class TurnCommand : Command
    {
        // Positive angles turn right; negative angles turn left.
        public float Degrees { get; }

        public TurnCommand(string sourceBlockId, float degrees) : base(sourceBlockId)
        {
            Degrees = degrees;
        }
    }
}
