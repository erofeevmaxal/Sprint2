using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialPanel : MonoBehaviour
    {
        public Text Title;
        public Text Body;
        public Text Progress;
        public Text Status;
        public Button Back;
        public Button Next;
        public Button Close;
        public Button Examples;
        public Button Practice;
        public Button Shooter;
        public Button Route;
        public Button Restart;
        public ScrollRect BodyScroll;

        internal RectTransform Rect => (RectTransform)transform;

        internal void ShowPage(int index, bool examples, bool completed)
        {
            showingPractice = false;
            var page = TutorialPages.Steps[index];
            Title.text = examples ? "Готовые программы" : page.Title;
            Body.text = examples ? TutorialPages.ExamplesBody : page.Body;
            Progress.text = examples ? "Добавление в новую вкладку"
                : $"Шаг {index + 1} из {TutorialPages.Steps.Length}" + (completed ? " · пройдено" : "");
            Back.interactable = examples || index > 0;
            Back.GetComponentInChildren<Text>(true).text = examples ? "К шагам" : "Назад";
            Next.gameObject.SetActive(!examples);
            Next.interactable = true;
            Next.GetComponentInChildren<Text>(true).text = index == TutorialPages.Steps.Length - 1 ? "Завершить" : "Далее";
            Examples.GetComponentInChildren<Text>(true).text = examples ? "К шагам" : "Примеры";
            Practice.GetComponentInChildren<Text>(true).text = "Практика";
            Shooter.GetComponentInChildren<Text>(true).text = "Добавить «Стрелок»";
            Route.GetComponentInChildren<Text>(true).text = "Добавить «Обход»";
            Shooter.gameObject.SetActive(examples || page.ShowShooter);
            Route.gameObject.SetActive(examples || page.ShowRoute);
            Canvas.ForceUpdateCanvases();
            BodyScroll.verticalNormalizedPosition = 1;
        }

        internal void SetCanAdd(bool value)
        {
            Shooter.interactable = Route.interactable = value;
        }

        public void SetCompact(bool compact)
        {
            Title.resizeTextForBestFit = true;
            Title.resizeTextMinSize = 14;
            Title.resizeTextMaxSize = 20;
            bool stacked = compact && Rect.rect.width < 640;
            Place(Close.transform as RectTransform, new Vector2(1, 1), new Vector2(-22, -22), new Vector2(28, 28));

            if (compact && !stacked)
            {
                Top(Title.rectTransform, 16, 300, 10, 32);
                Top(Progress.rectTransform, 16, 300, 44, 20);
                Fill((RectTransform)BodyScroll.transform, new Vector2(16, 42), new Vector2(-300, -70));
                Bottom(Status.rectTransform, 16, 300, 6, 32);
                RightButton(Back, 0, 0); RightButton(Next, 1, 0);
                RightToolButton(Examples, 0); RightToolButton(Practice, 1); RightToolButton(Restart, 2);
                RightButton(Shooter, 0, 2); RightButton(Route, 1, 2);
                return;
            }

            Top(Title.rectTransform, 16, 48, 12, stacked ? 32 : 46);
            Top(Progress.rectTransform, 16, 16, stacked ? 48 : 64, 20);
            Fill((RectTransform)BodyScroll.transform, new Vector2(16, stacked ? 154 : 218),
                new Vector2(-16, stacked ? -74 : -94));
            Bottom(Status.rectTransform, 16, 16, stacked ? 120 : 146, stacked ? 30 : 62);
            RowButton(Back, 0, 12); RowButton(Next, 1, 12);
            ToolButton(Examples, 0, stacked ? 48 : 56);
            ToolButton(Practice, 1, stacked ? 48 : 56);
            ToolButton(Restart, 2, stacked ? 48 : 56);
            RowButton(Shooter, 0, stacked ? 84 : 100); RowButton(Route, 1, stacked ? 84 : 100);
        }

        private static void RightButton(Button button, int column, int row) =>
            Place((RectTransform)button.transform, new Vector2(1, 0),
                new Vector2(column == 0 ? -218 : -80, 29 + row * 42), new Vector2(130, 34));

        private static void RightToolButton(Button button, int column)
        {
            const float width = (268 - 12) / 3f;
            Place((RectTransform)button.transform, new Vector2(1, 0),
                new Vector2(-283 + width * 0.5f + column * (width + 6), 71), new Vector2(width, 34));
        }

        private void ToolButton(Button button, int column, float bottom)
        {
            float width = (Rect.rect.width - 44) / 3;
            Place((RectTransform)button.transform, Vector2.zero,
                new Vector2(16 + width * 0.5f + column * (width + 6), bottom + 16), new Vector2(width, 32));
        }

        private static void RowButton(Button button, int column, float bottom)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(column * 0.5f, 0);
            rect.anchorMax = new Vector2((column + 1) * 0.5f, 0);
            rect.offsetMin = new Vector2(column == 0 ? 16 : 4, bottom);
            rect.offsetMax = new Vector2(column == 0 ? -4 : -16, bottom + 32);
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Top(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Bottom(RectTransform rect, float left, float right, float bottom, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        private static void Fill(RectTransform rect, Vector2 minimum, Vector2 maximum)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = minimum;
            rect.offsetMax = maximum;
        }
    }
}
