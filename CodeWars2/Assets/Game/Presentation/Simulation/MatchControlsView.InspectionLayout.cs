using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private void LayoutInspector()
        {
            bool visible = arenaViewport != null && arenaViewport.gameObject.activeInHierarchy
                && matchCanvas != null && !BlockHelpOpen
                && (tutorialPanel == null || !tutorialPanel.gameObject.activeInHierarchy);
            if (!visible)
            {
                InspectorPanel.gameObject.SetActive(false);
                if (InspectorHint != null) InspectorHint.transform.parent.gameObject.SetActive(false);
                return;
            }

            var arena = ScreenRect(arenaViewport);
            float scale = matchCanvas.scaleFactor;
            int count = world.EntityManager.GetBuffer<Match.RobotRosterEntry>(matchQuery.GetSingletonEntity(), true).Length;
            float bottom = count > 0 ? HandBounds(arena, count).yMin : arena.yMax;
            float width = Mathf.Min(320, arena.width / scale - 24);
            float height = Mathf.Min(400, (bottom - arena.yMin) / scale - 124);
            bool fits = width >= 200 && height >= 180;
            bool selected = inspectorDetails != null;
            InspectorPanel.gameObject.SetActive(selected && fits);
            if (selected && fits)
            {
                InspectorPanel.ApplyLayout(width, height);
                PlaceInspectionOverlay(InspectorPanel.Rect, new Vector2(arena.xMax - 12 * scale, arena.yMin + 112 * scale));
            }

            if (InspectorHint == null) return;
            InspectorHint.transform.parent.gameObject.SetActive(!selected || !fits);
            InspectorHint.text = selected && !fits
                ? "Расширь поле или открой «Симуляция», чтобы увидеть панель робота."
                : "Нажми на робота — покажем действия";
            var hint = (RectTransform)InspectorHint.transform.parent;
            hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0);
            hint.pivot = new Vector2(0.5f, 0);
            float trayWidth = count > 0 ? HandBounds(arena, count).width / scale : arena.width / scale - 24;
            hint.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(320, Mathf.Max(0, trayWidth)));
            hint.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, selected && !fits ? 40 : 28);
            PlaceInspectionOverlay(hint, new Vector2(arena.center.x, bottom));
        }

        private void PlaceInspectionOverlay(RectTransform rect, Vector2 guiPoint)
        {
            var parent = (RectTransform)rect.parent;
            var camera = matchCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : matchCanvas.worldCamera;
            var point = new Vector2(guiPoint.x, Screen.height - guiPoint.y);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, camera, out var local))
                rect.position = parent.TransformPoint(local);
        }
    }
}
