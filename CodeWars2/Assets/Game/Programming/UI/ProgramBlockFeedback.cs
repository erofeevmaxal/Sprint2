using System.Collections.Generic;
using Sprint2.Programming.Compilation;
using UBlockly.UGUI;
using UnityEngine;

namespace Sprint2.Programming
{
    internal sealed class ProgramBlockFeedback
    {
        private static readonly Color ErrorColor = new(0.78f, 0.16f, 0.16f);

        private readonly Dictionary<BlockView, Color> highlighted = new();
        private ProgramBlockTypes currentTypes;
        private CompilationError currentError;

        public void Show(WorkspaceView workspace, ProgramBlockTypes types, CompilationError error)
        {
            if (types == currentTypes && error == currentError) return;
            Clear();
            currentTypes = types;
            currentError = error;

            if (types != null)
            {
                foreach (var block in workspace.Workspace.BlockDB.Values)
                {
                    string type = types.ForBlock(block.ID);
                    switch (block.Type)
                    {
                        case "unit_create":
                            string display = ProgramBlockTypes.DisplayType(type);
                            if (display != null && display != block.GetFieldValue("TYPE"))
                                block.SetFieldValue("TYPE", display);
                            break;
                        case "unit_get":
                        case "unit_object_property":
                            block.OutputConnection.SetCheck(Check(type), disconnectIncompatible: false);
                            break;
                        case "unit_set":
                            string variableType = types.ForVariable(block.GetFieldValue("NAME"));
                            block.GetInput("VALUE").Connection.SetCheck(Check(variableType), disconnectIncompatible: false);
                            break;
                        case "unit_compare":
                            var comparisonCheck = Check(ProgramBlockTypes.ComparisonInputType(block.GetFieldValue("OP")));
                            block.GetInput("A").Connection.SetCheck(comparisonCheck, disconnectIncompatible: false);
                            block.GetInput("B").Connection.SetCheck(comparisonCheck, disconnectIncompatible: false);
                            break;
                    }
                }

                foreach (var typeError in types.Errors)
                    Highlight(workspace, typeError);
            }

            if (error != null) Highlight(workspace, error);
        }

        public void Clear()
        {
            foreach (var entry in highlighted)
                if (entry.Key != null) entry.Key.ChangeBgColor(entry.Value);

            highlighted.Clear();
            currentTypes = null;
            currentError = null;
        }

        private void Highlight(WorkspaceView workspace, CompilationError error)
        {
            var block = workspace.Workspace.GetBlockById(error.SourceBlockId);
            var view = block == null ? null : workspace.GetBlockView(block);
            var background = view == null ? null : view.GetComponent<CustomMeshImage>();
            if (background == null || highlighted.ContainsKey(view)) return;

            highlighted.Add(view, background.color);
            view.ChangeBgColor(ErrorColor);
        }

        private static List<string> Check(string type) => type == null ? null : new List<string> { type };
    }
}
