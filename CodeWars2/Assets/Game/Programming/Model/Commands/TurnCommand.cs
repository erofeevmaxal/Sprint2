namespace Sprint2.Programming.Model.Commands
{
    public sealed class TurnCommand : Command
    {
        // Positive angles turn right; negative angles turn left.
        public float Degrees { get; }
        public bool Absolute { get; }

        public TurnCommand(string sourceBlockId, float degrees, bool absolute = false) : base(sourceBlockId)
        {
            Degrees = degrees;
            Absolute = absolute;
        }
    }
}
