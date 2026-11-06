using UBlockly.UGUI;
using UnityEngine;

namespace Sprint2.Programming
{
    internal sealed class ExecutingBlockHighlight
    {
        private static readonly Color ActiveColor = new Color(1f, 0.78f, 0.3f);

        private CustomMeshImage highlighted;
        private Color originalColor;

        public void Show(WorkspaceView workspace, string blockId)
        {
            var block = string.IsNullOrEmpty(blockId) ? null : workspace.Workspace.GetBlockById(blockId);
            var view = block == null ? null : workspace.GetBlockView(block);
            var background = view == null ? null : view.GetComponent<CustomMeshImage>();
            if (highlighted == background) return;

            Clear();
            if (background == null) return;

            highlighted = background;
            originalColor = highlighted.color;
            highlighted.color = ActiveColor;
        }

        public void Clear()
        {
            if (highlighted != null) highlighted.color = originalColor;
            highlighted = null;
        }
    }
}
