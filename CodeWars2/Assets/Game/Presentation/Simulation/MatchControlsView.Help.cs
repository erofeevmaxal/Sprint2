using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private RectTransform blockHelpPanel;
        private RectTransform blockHelpOpener;

        public void ConfigureBlockHelpInput(RectTransform panel, RectTransform opener)
        {
            blockHelpPanel = panel;
            blockHelpOpener = opener;
        }

        private bool BlockHelpOpen => blockHelpPanel != null && blockHelpPanel.gameObject.activeInHierarchy;

        private bool BlockHelpBlocksPointer(Vector2 guiPoint)
        {
            var point = new Vector2(guiPoint.x, Screen.height - guiPoint.y);
            var camera = matchCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : matchCanvas.worldCamera;
            return Contains(blockHelpOpener, point, camera);
        }
    }
}
