using Sprint2.Training;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static partial class TrainingHudAssets
    {
        private static Image SurfaceBox(string name, Transform parent, Color color, bool catchesInput)
        {
            var image = Box(name, parent, color);
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.raycastTarget = catchesInput;
            return image;
        }

        private static Text Label(string name, Transform parent, string caption, int size, Color color)
        {
            var text = MenuAssets.Label(name, parent, caption, size, Vector2.zero, Vector2.zero, color);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            return text;
        }

        private static Button Action(string name, Transform parent, string caption, int size, bool primary = false)
        {
            var button = Button(name, parent, caption, size);
            button.image.color = primary ? Lime : Face;
            var label = button.GetComponentInChildren<Text>();
            label.color = primary ? Surface : TextInk;
            label.fontStyle = FontStyle.Bold;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static void Place(RectTransform rect, float left, float width, float top, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Right(Button button, float right, float width)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-right, -4);
            rect.sizeDelta = new Vector2(width, 24);
        }

        private static void Stretch(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -top-height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void BuildAnswers(TrainingHud hud)
        {
            var row = Rect("PredictionChoices", hud.Card);
            row.anchorMin = Vector2.zero;
            row.anchorMax = Vector2.right;
            row.offsetMin = new Vector2(16, 10);
            row.offsetMax = new Vector2(-16, 45);
            hud.Answers = row;
            hud.FirstChoice = Action("First", row, "", 14);
            hud.SecondChoice = Action("Second", row, "", 14);
            hud.FirstChoiceText = hud.FirstChoice.GetComponentInChildren<Text>();
            hud.SecondChoiceText = hud.SecondChoice.GetComponentInChildren<Text>();
            var first = (RectTransform)hud.FirstChoice.transform;
            var second = (RectTransform)hud.SecondChoice.transform;
            first.anchorMin = Vector2.zero;
            first.anchorMax = new Vector2(0.5f, 1);
            first.offsetMin = Vector2.zero;
            first.offsetMax = new Vector2(-3, 0);
            second.anchorMin = new Vector2(0.5f, 0);
            second.anchorMax = Vector2.one;
            second.offsetMin = new Vector2(3, 0);
            second.offsetMax = Vector2.zero;
            var navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = hud.SecondChoice };
            hud.FirstChoice.navigation = navigation;
            navigation.selectOnLeft = hud.FirstChoice;
            navigation.selectOnRight = null;
            hud.SecondChoice.navigation = navigation;
            row.gameObject.SetActive(false);
        }

        private static void BuildTarget(TrainingHud hud, RectTransform root)
        {
            hud.Target = Rect("WorldTarget", root);
            hud.Target.sizeDelta = new Vector2(40, 40);
            foreach (var x in new[] { 0, 1 })
            foreach (var y in new[] { 0, 1 })
            {
                var corner = new Vector2(x, y);
                foreach (var size in new[] { new Vector2(9, 3), new Vector2(3, 9) })
                {
                    var mark = Box($"{x}{y}-{size.x}", hud.Target, Lime);
                    mark.raycastTarget = false;
                    mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = mark.rectTransform.pivot = corner;
                    mark.rectTransform.sizeDelta = size;
                    mark.rectTransform.anchoredPosition = Vector2.zero;
                }
            }
            var tag = SurfaceBox("TargetCaption", hud.Target, Surface, false);
            tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0.5f, 0);
            tag.rectTransform.pivot = new Vector2(0.5f, 1);
            tag.rectTransform.sizeDelta = new Vector2(128, 23);
            tag.rectTransform.anchoredPosition = new Vector2(0, -4);
            hud.TargetName = Label("Text", tag.transform, "Обычный", 13, Lime);
            hud.TargetName.alignment = TextAnchor.MiddleCenter;
            Fill(hud.TargetName.rectTransform);
            hud.Target.gameObject.SetActive(false);
        }
    }
}
