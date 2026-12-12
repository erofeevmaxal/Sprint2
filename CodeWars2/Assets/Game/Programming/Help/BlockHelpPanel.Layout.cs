using UnityEngine;

namespace Sprint2.Programming.Help
{
    public sealed partial class BlockHelpPanel
    {
        public void ApplyLayout()
        {
            float width = Mathf.Max(1, Mathf.Min(1180, Rect.rect.width - 32));
            float height = Mathf.Max(1, Mathf.Min(740, Rect.rect.height - 32));
            Window.anchorMin = Window.anchorMax = new Vector2(0.5f, 0.5f);
            Window.pivot = new Vector2(0.5f, 0.5f);
            Window.anchoredPosition = Vector2.zero;
            Window.sizeDelta = new Vector2(width, height);
            bool compact = width < 800;

            Top(HeaderTitle.rectTransform, 20, 64, 16, 32);
            Top((RectTransform)Close.transform, width - 48, 12, 12, 36);
            Top((RectTransform)SearchInput.transform, 16, compact ? 60 : width * 0.46f, 62, 36);
            Top((RectTransform)ClearSearch.transform, compact ? width - 52 : width * 0.54f + 4,
                compact ? 16 : width * 0.46f - 40, 62, 36);
            if (compact)
            {
                Top((RectTransform)CategoryDropdown.transform, 16, width * 0.44f, 106, 34);
                Top((RectTransform)FavoritesOnly.transform, width * 0.58f, 16, 106, 34);
                Top(ResultCount.rectTransform, 16, 16, 148, 22);
                Top((RectTransform)ListScroll.transform, 16, 16, 174, Mathf.Min(170, height * 0.25f));
                float detailTop = 182 + Mathf.Min(170, height * 0.25f);
                Fill((RectTransform)DetailsScroll.transform, 16, 16, detailTop, 16);
            }
            else
            {
                Top((RectTransform)CategoryDropdown.transform, width * 0.54f + 48, 196, 62, 36);
                Top((RectTransform)FavoritesOnly.transform, width - 184, 16, 62, 36);
                Top(ResultCount.rectTransform, 16, width - 340, 112, 22);
                Fill((RectTransform)ListScroll.transform, 16, width - 340, 140, 16);
                Fill((RectTransform)DetailsScroll.transform, 356, 16, 112, 16);
            }
            EmptyResults.rectTransform.anchorMin = Vector2.zero;
            EmptyResults.rectTransform.anchorMax = Vector2.one;
            EmptyResults.rectTransform.offsetMin = new Vector2(14, 14);
            EmptyResults.rectTransform.offsetMax = new Vector2(-14, -14);
        }

        private static void Top(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Fill(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
