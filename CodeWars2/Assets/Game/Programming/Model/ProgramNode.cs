namespace Sprint2.Programming.Model
{
    public abstract class ProgramNode
    {
        public string SourceBlockId { get; }

        protected ProgramNode(string sourceBlockId)
        {
            SourceBlockId = sourceBlockId;
        }
    }
}
