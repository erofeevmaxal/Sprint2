using System.Linq;
using UBlockly.UGUI;
using UnityEngine;

namespace Sprint2.Programming
{
    internal static class ProgramBlockStyle
    {
        internal static void Apply(BlockView view)
        {
            var block = view.Block;
            if (block == null) return;
            string output = block.OutputConnection?.Check?.FirstOrDefault();
            Color? color = output switch
            {
                "Bool" => new Color(0.78f, 0.22f, 0.22f),
                "Position" => new Color(0.22f, 0.44f, 0.82f),
                "Entity" => new Color(0.88f, 0.72f, 0.19f),
                _ => null
            };
            if (block.Type == "unit_candidate")
            {
                var parent = block.ParentBlock;
                while (parent != null && parent.Type is not ("unit_nearest_matching" or "unit_matching_objects")) parent = parent.ParentBlock;
                if (parent?.Type == "unit_matching_objects") color = new Color(0.55f, 0.38f, 0.7f);
            }
            if (block.Type == "unit_matching_objects") color = new Color(0.55f, 0.38f, 0.7f);
            if (color.HasValue) view.ChangeBgColor(color.Value);
        }
    }
}
