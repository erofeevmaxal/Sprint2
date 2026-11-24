using System.Collections.Generic;
using System.Xml.Linq;
using Sprint2.Programming.Model;
using UBlockly;

namespace Sprint2.Programming
{
    internal sealed class MapSelectionReferences
    {
        private readonly HashSet<MapReference> references = new HashSet<MapReference>();
        private readonly List<string> snapshots = new List<string>();

        internal IReadOnlyCollection<MapReference> Read(string[] programs, int activeCount)
        {
            bool changed = snapshots.Count != activeCount;
            for (int i = 0; !changed && i < activeCount; i++)
                changed = snapshots[i] != programs[i];
            if (!changed) return references;

            references.Clear();
            snapshots.Clear();
            for (int i = 0; i < activeCount; i++)
            {
                string program = programs[i];
                snapshots.Add(program);
                foreach (var field in SavedFields(XElement.Parse(program)))
                {
                    var reference = ReadField(field);
                    if (reference.Kind != MapReferenceKind.None) references.Add(reference);
                }
            }
            return references;
        }

        internal static string ClearSaved(string program, MapReference reference)
        {
            var xml = XElement.Parse(program);
            bool changed = false;
            foreach (var field in SavedFields(xml))
            {
                if (!ReadField(field).Equals(reference)) continue;
                field.Value = MapReference.Empty;
                changed = true;
            }
            return changed ? xml.ToString(SaveOptions.DisableFormatting) : program;
        }

        internal static string ClearObjectReferences(string program)
        {
            var xml = XElement.Parse(program);
            bool changed = false;
            foreach (var field in SavedFields(xml))
            {
                var kind = ReadField(field).Kind;
                if (kind != MapReferenceKind.Object && kind != MapReferenceKind.Zone) continue;

                field.Value = MapReference.Empty;
                changed = true;
            }
            return changed ? xml.ToString(SaveOptions.DisableFormatting) : program;
        }

        internal static void ClearWorkspace(Workspace workspace, MapReference reference)
        {
            foreach (var block in workspace.BlockDB.Values)
            {
                string name = MapReference.FieldName(block.Type);
                if (name == null) continue;

                var field = block.GetField(name);
                if (MapReference.Read(block.Type, field.GetValue()).Equals(reference))
                    field.SetValue(MapReference.Empty);
            }
        }

        private static MapReference ReadField(XElement field) =>
            MapReference.Read((string)field.Parent.Attribute("type"), field.Value);

        private static IEnumerable<XElement> SavedFields(XElement xml)
        {
            foreach (var field in xml.Descendants())
            {
                if (field.Name.LocalName != "field") continue;
                string name = MapReference.FieldName((string)field.Parent.Attribute("type"));
                if (name != null && (string)field.Attribute("name") == name) yield return field;
            }
        }
    }
}
