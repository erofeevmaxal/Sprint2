using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Help
{
    public sealed partial class BlockHelpPanel : MonoBehaviour
    {
        public RectTransform Window;
        public Text HeaderTitle;
        public Button Close;
        public InputField SearchInput;
        public Button ClearSearch;
        public Dropdown CategoryDropdown;
        public Toggle FavoritesOnly;
        public ScrollRect ListScroll;
        public ScrollRect DetailsScroll;
        public Button[] Results;
        public Text ResultCount;
        public Text EmptyResults;
        public Text DetailsTitle;
        public Text Category;
        public Text Summary;
        public Text Usage;
        public Text Example;
        public Text Notes;
        public Text ValueType;
        public Button FavoriteButton;
        public Text RelatedHeading;
        public Button[] Related;

        public RectTransform Rect => (RectTransform)transform;
        public IReadOnlyList<BlockHelpEntry> CurrentResults { get; private set; } = Array.Empty<BlockHelpEntry>();
        public IReadOnlyList<string> RelatedTypes { get; private set; } = Array.Empty<string>();

        public void SetResults(IReadOnlyList<BlockHelpEntry> entries, string selectedType)
        {
            int count = Mathf.Min(entries.Count, Results.Length);
            bool changed = count != CurrentResults.Count;
            var current = new BlockHelpEntry[count];
            for (int i = 0; i < count; i++)
            {
                current[i] = entries[i];
                if (!changed && CurrentResults[i].Type != current[i].Type) changed = true;
            }
            CurrentResults = current;

            for (int i = 0; i < Results.Length; i++)
            {
                bool visible = i < count;
                Results[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var entry = current[i];
                bool selected = entry.Type == selectedType;
                Results[i].image.color = selected ? new Color(0.77f, 0.95f, 0.42f) : new Color(0.094f, 0.125f, 0.106f);
                var label = Results[i].GetComponentInChildren<Text>(true);
                label.text = entry.Title + "\n" + entry.Category;
                label.color = selected ? new Color(0.10f, 0.15f, 0.06f) : new Color(0.91f, 0.94f, 0.90f);
            }
            ResultCount.text = "Найдено: " + count;
            EmptyResults.gameObject.SetActive(count == 0);
            if (count == 0) ClearEntry();
            if (changed) ListScroll.verticalNormalizedPosition = 1;
        }

        public void ShowEntry(BlockHelpEntry entry)
        {
            if (entry == null) { ClearEntry(); return; }
            DetailsTitle.text = entry.Title;
            Category.text = entry.Category;
            Summary.text = entry.Summary;
            Section(Usage, "Как использовать", entry.Usage);
            Section(Example, "Пример", entry.Example);
            Section(Notes, "Важно", entry.Notes);
            Section(ValueType, "Значение", entry.ValueType);
            FavoriteButton.gameObject.SetActive(true);

            var types = entry.Related ?? Array.Empty<string>();
            int count = Mathf.Min(types.Length, Related.Length);
            var related = new string[count];
            for (int i = 0; i < Related.Length; i++)
            {
                Related[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                related[i] = types[i];
                Related[i].GetComponentInChildren<Text>(true).text =
                    BlockHelpCatalog.TryGet(types[i], out var other) ? other.Title : types[i];
            }
            RelatedTypes = related;
            RelatedHeading.gameObject.SetActive(count > 0);
            Canvas.ForceUpdateCanvases();
            DetailsScroll.verticalNormalizedPosition = 1;
        }

        public void EnsureSelectedVisible(string type)
        {
            int index = -1;
            for (int i = 0; i < CurrentResults.Count; i++)
                if (CurrentResults[i].Type == type) { index = i; break; }
            if (index < 0) return;

            Canvas.ForceUpdateCanvases();
            var viewport = ListScroll.viewport;
            float overflow = ListScroll.content.rect.height - viewport.rect.height;
            if (overflow <= 0) return;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, Results[index].transform);
            float offset = bounds.max.y > viewport.rect.yMax ? bounds.max.y - viewport.rect.yMax
                : bounds.min.y < viewport.rect.yMin ? bounds.min.y - viewport.rect.yMin : 0;
            ListScroll.StopMovement();
            ListScroll.verticalNormalizedPosition = Mathf.Clamp01(ListScroll.verticalNormalizedPosition + offset / overflow);
        }

        public void SetFavorite(bool value) => FavoriteButton.GetComponentInChildren<Text>(true).text =
            value ? "★ В избранном" : "☆ В избранное";

        private void ClearEntry()
        {
            DetailsTitle.text = "Команды не найдены";
            Category.text = "Измени запрос или фильтры";
            Summary.text = string.Empty;
            foreach (var text in new[] { Usage, Example, Notes, ValueType }) text.gameObject.SetActive(false);
            FavoriteButton.gameObject.SetActive(false);
            RelatedHeading.gameObject.SetActive(false);
            foreach (var button in Related) button.gameObject.SetActive(false);
            RelatedTypes = Array.Empty<string>();
        }

        private static void Section(Text label, string heading, string value)
        {
            label.gameObject.SetActive(!string.IsNullOrWhiteSpace(value));
            label.text = heading + "\n" + value;
        }
    }
}
