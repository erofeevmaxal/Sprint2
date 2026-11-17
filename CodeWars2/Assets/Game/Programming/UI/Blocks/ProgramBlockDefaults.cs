using System.Collections.Generic;
using System.Linq;
using UBlockly;
using UBlockly.UGUI;
using UnityEngine;

namespace Sprint2.Programming
{
    internal sealed class ProgramBlockDefaults
    {
        private readonly HashSet<UBlockly.Input> initialized = new();
        private readonly HashSet<FieldDropdown> named = new();
        private readonly Dictionary<int, string> styles = new();

        internal void Refresh(WorkspaceView workspace)
        {
            var blocks = workspace.Workspace.BlockDB.Values.ToArray();
            foreach (var block in blocks)
            {
                var view = workspace.GetBlockView(block);
                if (view == null) continue;
                string style = string.Join(",", block.OutputConnection?.Check ?? new List<string>()) + ":" + CandidateFilter(block);
                int viewId = view.GetInstanceID();
                if (!styles.TryGetValue(viewId, out var previousStyle) || previousStyle != style)
                {
                    ProgramBlockStyle.Apply(view);
                    styles[viewId] = style;
                }
                if (block.Type == "unit_change_state" && block.GetField("STATE") is FieldDropdown dropdown)
                {
                    if (named.Add(dropdown)) StateMenu.Update(dropdown, workspace);
                }
                if (view.InToolbox) continue;
                if (ProcedureDB.IsDefinition(block)) workspace.Workspace.ProcedureDB.AddDefinition(block);
                else if (ProcedureDB.IsCaller(block)) workspace.Workspace.ProcedureDB.AddCaller(block);

                foreach (var input in block.InputList.ToArray())
                {
                    if (input.Name == "TARGET" && block.GetField("TARGET_KIND") is FieldDropdown targetKind)
                    {
                        string targetType = input.Connection?.TargetBlock?.OutputConnection?.Check?.FirstOrDefault();
                        if (targetType is "Entity" or "Position") targetKind.SetValue(targetType);
                    }
                    if (input.Connection?.Type != Define.EConnection.InputValue ||
                        !initialized.Add(input) || input.Connection.TargetBlock != null) continue;
                    if (input.Connection.Check?.SequenceEqual(new[] { "Int" }) == true)
                    {
                        var number = New(workspace, "unit_int");
                        number.SetFieldValue("VALUE", input.Name switch
                        {
                            "RANGE" => "5", "INTERVAL" => "2", "RADIUS" => "3", _ => "1"
                        });
                        input.Connection.Connect(number.OutputConnection);
                    }
                    else if (block.Type == "unit_nearest_object" && input.Name == "KIND")
                        input.Connection.Connect(New(workspace, "unit_kind_value").OutputConnection);
                    else if (block.Type is "unit_nearest_matching" or "unit_matching_objects" && input.Name == "PREDICATE")
                    {
                        var compare = New(workspace, "unit_compare");
                        var property = New(workspace, "unit_entity_type");
                        property.GetInput("ENTITY").Connection.Connect(New(workspace, "unit_candidate").OutputConnection);
                        compare.GetInput("A").Connection.Connect(property.OutputConnection);
                        var kind = New(workspace, "unit_kind_value");
                        kind.SetFieldValue("KIND", "Robot");
                        compare.GetInput("B").Connection.Connect(kind.OutputConnection);
                        input.Connection.Connect(compare.OutputConnection);
                    }
                }
            }
        }

        internal static Block New(WorkspaceView workspace, string type)
        {
            var block = workspace.Workspace.NewBlock(type);
            block.XY = new Vector2(80, -80);
            workspace.BuildBlockView(block);
            return block;
        }

        private static string CandidateFilter(Block block)
        {
            if (block.Type != "unit_candidate") return "";
            for (var parent = block.ParentBlock; parent != null; parent = parent.ParentBlock)
                if (parent.Type is "unit_nearest_matching" or "unit_matching_objects") return parent.Type;
            return "";
        }
    }
}
