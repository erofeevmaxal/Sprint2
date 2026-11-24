using System.Linq;
using System.Xml.Linq;

namespace Sprint2.Programming
{
    internal static class RetiredBlockCleanup
    {
        internal static string Update(string program)
        {
            var xml = XElement.Parse(program);
            bool changed = false;
            foreach (var block in xml.Descendants().Where(element => element.Name.LocalName is "block" or "shadow")
                         .Reverse().ToArray())
            {
                string type = (string)block.Attribute("type");
                if (type is "unit_request_point" or "unit_request_object" or "unit_request_ready")
                {
                    var input = block.Parent;
                    block.Remove();
                    if (input.Name.LocalName == "value" && !input.HasElements) input.Remove();
                    changed = true;
                }
                else if (block.Name.LocalName == "shadow") continue;
                else if (type is "unit_shooting_range" or "unit_stop_shooting" or "unit_launch_cannon" or
                    "unit_activate_ability" or "unit_change_ability" or "unit_auto_ability")
                {
                    var next = block.Element(block.Name.Namespace + "next")?.Element(block.Name);
                    if (next == null) block.Remove();
                    else block.ReplaceWith(next);
                    changed = true;
                }
                else if (type is "unit_shoot_target" or "unit_start_shooting" or
                         "unit_start_shooting_target" or "unit_push_object")
                {
                    block.SetAttributeValue("type", "unit_shoot");
                    block.Elements().Where(element => element.Name.LocalName != "next").Remove();
                    changed = true;
                }
            }
            return changed ? xml.ToString(SaveOptions.DisableFormatting) : program;
        }
    }
}
