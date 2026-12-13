using System;
using System.Collections.Generic;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private void LayoutPracticeRail()
        {
            if (book is not PracticeRuleBook squad) return;
            bool names = !expanded && !Busy;
            float width = names ? Mathf.Min(144, Mathf.Max(114, Root.rect.width * 0.3f)) : 50;
            var view = (RectTransform)Rail.parent;
            view.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 2);
            Rail.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 2);
            for (int i = 0; i < tabs.Count; i++)
            {
                var tab = tabs[i];
                tab.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                tab.Icon.rectTransform.sizeDelta = tab.Rect.sizeDelta;
                string title = squad.KindFor(i) is RobotKind kind ? RobotLessonRoles.Name(kind) : ProgramName(i);
                tab.Caption.text = names ? $"{i + 1}  {ShortTitle(title)}" : (i + 1).ToString();
                tab.Caption.alignment = names ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                tab.Caption.resizeTextForBestFit = names;
                tab.Caption.resizeTextMinSize = 10;
                tab.Caption.resizeTextMaxSize = 15;
                tab.Caption.horizontalOverflow = HorizontalWrapMode.Wrap;
                tab.Caption.verticalOverflow = VerticalWrapMode.Truncate;
                var area = tab.Caption.rectTransform;
                area.anchorMin = Vector2.zero;
                area.anchorMax = Vector2.one;
                area.offsetMin = new Vector2(names ? 5 : 0, 2);
                area.offsetMax = new Vector2(names ? -14 : -9, -2);
            }
        }

        public void RevealPracticeTactic(RobotKind kind)
        {
            if (book is not PracticeRuleBook squad || expanded || Busy || dragging) return;
            int slot = squad.SlotFor(kind);
            if (slot < 0 || slot >= tabs.Count) return;
            var tab = tabs[slot].Rect;
            var view = (RectTransform)Rail.parent;
            float top = -tab.anchoredPosition.y;
            float bottom = top + tab.rect.height;
            float current = Rail.anchoredPosition.y;
            float next = Mathf.Clamp(current, Mathf.Max(0, bottom - view.rect.height), top);
            if (Mathf.Approximately(current, next)) return;
            view.GetComponent<UnityEngine.UI.ScrollRect>().StopMovement();
            Rail.anchoredPosition = new Vector2(Rail.anchoredPosition.x, next);
        }

        private string TabTooltip(int slot) =>
            practice && book is PracticeRuleBook squad && squad.KindFor(slot) is RobotKind kind
                ? $"{RobotLessonRoles.Name(kind)} · {ShortTitle(ProgramName(slot))}" : ProgramName(slot);

        private void NewProgram(RuleButton source)
        {
            if (book is PracticeRuleBook squad)
            {
                var options = new List<(string, Action)> { ("Пустая программа", () => OpenNewTab(book.Add(), true)) };
                foreach (var robot in PracticeTactics.Kinds)
                {
                    if (squad.SlotFor(robot) >= 0) continue;
                    options.Add((RobotLessonRoles.Name(robot), () =>
                    {
                        int slot = squad.AddTactic(robot);
                        OpenNewTab(book.Programs[slot], false);
                    }));
                }
                if (options.Count > 1)
                {
                    Menu(source.Rect, options.ToArray());
                    return;
                }
            }
            OpenNewTab(book.Add(), true);
        }

        private void OpenNewTab(RuleProgram program, bool rename)
        {
            Select(book.Programs.IndexOf(program));
            Save();
            Rail.anchoredPosition = new Vector2(0, Mathf.Max(0, Rail.rect.height - ((RectTransform)Rail.parent).rect.height));
            if (rename) FocusTitle();
        }
    }
}
