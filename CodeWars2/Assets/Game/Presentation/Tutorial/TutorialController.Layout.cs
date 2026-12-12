using Sprint2.Programming;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialController
    {
        private Vector2 originalMinimum;
        private Vector2 originalMaximum;
        private RectTransform warning;
        private Vector2 originalWarningMinimum;
        private Vector2 originalWarningMaximum;

        private void ApplyLayout()
        {
            var parent = (RectTransform)Content.parent;
            bool compact = parent.rect.width < 1100 || parent.rect.height < 520;
            var panel = Panel.Rect;
            float warningOffset = 0;
            if (compact)
            {
                float height = parent.rect.width < 640 ? 340 : 240;
                panel.anchorMin = Vector2.zero;
                panel.anchorMax = Vector2.right;
                panel.offsetMin = originalMinimum;
                panel.offsetMax = new Vector2(originalMaximum.x, originalMinimum.y + height);
                Content.offsetMin = originalMinimum + new Vector2(0, height + 8);
                Content.offsetMax = originalMaximum;
                warningOffset = height + 8;
            }
            else
            {
                const float width = 330;
                panel.anchorMin = Vector2.right;
                panel.anchorMax = Vector2.one;
                panel.offsetMin = new Vector2(originalMaximum.x - width, originalMinimum.y);
                panel.offsetMax = originalMaximum;
                Content.offsetMin = originalMinimum;
                Content.offsetMax = originalMaximum - new Vector2(width + 8, 0);
            }
            warning.offsetMin = originalWarningMinimum + Vector2.up * warningOffset;
            warning.offsetMax = originalWarningMaximum + Vector2.up * warningOffset;
            Panel.SetCompact(compact);
        }

        private void UpdateHighlight()
        {
            if (BaseHighlight != null)
            {
                BaseHighlight.gameObject.SetActive(false);
                if (!practice && !examples && TutorialPages.Steps[page].Focus == TutorialFocus.TerritoryScore
                    && MatchControls.TryGetTutorialBaseBounds(out var baseBounds))
                    ShowHighlight(BaseHighlight, baseBounds);
            }
            if (Highlight == null) return;
            Highlight.gameObject.SetActive(false);
            if (examples || practice) return;

            Rect bounds;
            switch (TutorialPages.Steps[page].Focus)
            {
                case TutorialFocus.TerritoryScore:
                    var score = Menu.GetComponent<MatchViewLayout>().SimulationPanel.Find("TerritoryScore") as RectTransform;
                    if (score == null || !score.gameObject.activeInHierarchy) return;
                    bounds = ScreenBounds(score);
                    break;
                case TutorialFocus.RobotHand:
                    if (!MatchControls.TryGetTutorialHandBounds(out bounds)) return;
                    break;
                case TutorialFocus.ProgramTabs:
                    if (!Editor.gameObject.activeInHierarchy) return;
                    bounds = ScreenBounds(Editor.ProgramTabs);
                    break;
                case TutorialFocus.Workspace:
                    if (!Editor.gameObject.activeInHierarchy) return;
                    var scroll = Editor.Workspace.CodingArea.GetComponentInParent<ScrollRect>();
                    if (scroll == null) return;
                    bounds = ScreenBounds(scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform);
                    break;
                default:
                    return;
            }

            ShowHighlight(Highlight, bounds);
        }

        private static void ShowHighlight(RectTransform highlight, Rect bounds)
        {
            var canvas = highlight.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var parent = (RectTransform)highlight.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, bounds.min, camera, out var minimum);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, bounds.max, camera, out var maximum);
            highlight.anchorMin = highlight.anchorMax = parent.pivot;
            highlight.pivot = Vector2.zero;
            highlight.anchoredPosition = minimum;
            highlight.sizeDelta = maximum - minimum;
            highlight.gameObject.SetActive(true);
        }

        private static Rect ScreenBounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var minimum = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var maximum = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
        }
    }
}
