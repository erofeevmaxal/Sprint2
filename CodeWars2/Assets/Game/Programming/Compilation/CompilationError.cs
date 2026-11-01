namespace Sprint2.Programming.Compilation
{
    public sealed class CompilationError
    {
        public string SourceBlockId { get; }
        public string Message { get; }

        public CompilationError(string sourceBlockId, string message)
        {
            SourceBlockId = sourceBlockId;
            Message = message;
        }
    }
}
