using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Sprint2.Presentation.Simulation.Inspection
{
    public static class ProgramSnapshotIdentity
    {
        public static bool Matches(string assignedXml, string editorXml)
        {
            if (string.IsNullOrWhiteSpace(assignedXml) || string.IsNullOrWhiteSpace(editorXml)) return false;
            try
            {
                var assigned = Read(assignedXml);
                var editor = Read(editorXml);
                return assigned != null && editor != null && XNode.DeepEquals(assigned, editor);
            }
            catch (XmlException)
            {
                return false;
            }
        }

        private static XElement Read(string xml)
        {
            using var input = new StringReader(xml);
            using var reader = XmlReader.Create(input, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });
            var root = XElement.Load(reader, LoadOptions.PreserveWhitespace);
            if (root.Name.LocalName != "xml") return null;
            Normalize(root);
            return root;
        }

        private static void Normalize(XElement element)
        {
            bool block = element.Name.LocalName is "block" or "shadow";
            var attributes = element.Attributes().Where(attribute => !block || attribute.Name.NamespaceName.Length != 0
                || attribute.Name.LocalName is not ("x" or "y" or "collapsed"))
                .OrderBy(attribute => attribute.Name.NamespaceName, StringComparer.Ordinal)
                .ThenBy(attribute => attribute.Name.LocalName, StringComparer.Ordinal)
                .Select(attribute => new XAttribute(attribute)).ToArray();
            element.ReplaceAttributes(attributes);

            // XML indentation is irrelevant; field text and mixed content remain exact.
            var text = element.Nodes().OfType<XText>().ToArray();
            if (element.HasElements && text.All(node => node is not XCData && string.IsNullOrWhiteSpace(node.Value)))
                foreach (var node in text) node.Remove();

            // The compiler can resolve duplicate procedures/variable declarations by source order.
            foreach (var child in element.Elements()) Normalize(child);
        }
    }
}
