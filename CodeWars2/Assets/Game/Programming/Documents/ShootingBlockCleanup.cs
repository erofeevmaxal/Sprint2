using System.Linq;
using System.Xml.Linq;

namespace Sprint2.Programming
{
    internal static class ShootingBlockCleanup
    {
        internal static string RemoveRange(string program)
        {
            var xml = XElement.Parse(program);
            bool changed = false;
            foreach (var block in xml.Descendants("block").Reverse().ToArray())
            {
                string type = (string)block.Attribute("type");
                if (type == "unit_shooting_range")
                {
                    var next = block.Element("next")?.Element("block");
                    if (next == null) block.Remove();
                    else block.ReplaceWith(next);
                    changed = true;
                }
                else if (type is "unit_shoot_target" or "unit_start_shooting")
                {
                    var range = block.Elements("value").FirstOrDefault(value => (string)value.Attribute("name") == "RANGE");
                    if (range != null) { range.Remove(); changed = true; }

                    var inputs = block.Element("mutation")?.Attribute("inputs");
                    if (inputs != null && inputs.Value.Split(',').Contains("RANGE"))
                    {
                        inputs.Value = string.Join(",", inputs.Value.Split(',').Where(name => name != "RANGE"));
                        changed = true;
                    }
                    if (type == "unit_shoot_target" && block.Element("mutation") is { } mutation)
                    {
                        mutation.Remove();
                        changed = true;
                    }
                }
            }
            return changed ? xml.ToString(SaveOptions.DisableFormatting) : program;
        }
    }
}
