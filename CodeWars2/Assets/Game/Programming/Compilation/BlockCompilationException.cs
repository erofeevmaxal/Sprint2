using System;
using System.Xml.Linq;

namespace Sprint2.Programming.Compilation
{
    internal sealed class BlockCompilationException : Exception
    {
        public string SourceBlockId { get; }

        public BlockCompilationException(XElement block, string message) : base(message)
        {
            SourceBlockId = BlockXml.Id(block);
        }
    }
}
