using System;

namespace Sprint2.Programming.Help
{
    public sealed class BlockHelpEntry
    {
        public readonly string Type;
        public readonly string Title;
        public readonly string Category;
        public readonly string Summary;
        public readonly string Usage;
        public readonly string Example;
        public readonly string Notes;
        public readonly string ValueType;
        public readonly string[] Related;

        public BlockHelpEntry(string type, string title, string category, string summary,
            string usage, string example, string notes, string valueType, params string[] related)
        {
            Type = type;
            Title = title;
            Category = category;
            Summary = summary;
            Usage = usage;
            Example = example;
            Notes = notes;
            ValueType = valueType;
            Related = related == null ? Array.Empty<string>() : (string[])related.Clone();
        }
    }
}
