using System.Linq;
using UBlockly;
using UBlockly.UGUI;

namespace Sprint2.Programming
{
    internal static class StateMenu
    {
        internal static void Update(FieldDropdown field, WorkspaceView workspace)
        {
            string current = field.GetValue();
            field.SetOptions(() =>
            {
                var names = workspace.Workspace.GetTopBlocks(false).Where(block => block.Type == "unit_state")
                    .Select(block => block.GetFieldValue("NAME")).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct().ToArray();
                return names.Length == 0 ? new[] { new FieldDropdownMenu { Text = "Нет состояний", Value = "" } }
                    : names.Select(name => new FieldDropdownMenu { Text = name, Value = name }).ToArray();
            });
            if (field.GetOptions().Any(option => option.Value == current)) field.SetValue(current);
        }
    }
}
