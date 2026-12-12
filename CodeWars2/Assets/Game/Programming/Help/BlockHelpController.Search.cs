using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Help
{
    public sealed partial class BlockHelpController
    {
        private void BindSearch()
        {
            var categories = new List<string> { "Все категории" };
            categories.AddRange(BlockHelpCatalog.Categories);
            Panel.CategoryDropdown.ClearOptions();
            Panel.CategoryDropdown.AddOptions(categories);
            Panel.SearchInput.characterLimit = 128;
            Panel.SearchInput.onValueChanged.AddListener(_ => RefreshResults());
            Panel.CategoryDropdown.onValueChanged.AddListener(_ => RefreshResults());
            Panel.FavoritesOnly.onValueChanged.AddListener(_ => RefreshResults());
            Panel.ClearSearch.onClick.AddListener(() =>
            {
                Panel.SearchInput.text = "";
                Panel.SearchInput.ActivateInputField();
            });
            for (int i = 0; i < Panel.Results.Length; i++)
            {
                int index = i;
                Panel.Results[i].onClick.AddListener(() => SelectResult(index));
            }
            for (int i = 0; i < Panel.Related.Length; i++)
            {
                int index = i;
                Panel.Related[i].onClick.AddListener(() => SelectRelated(index));
            }
        }

        private void RefreshResults()
        {
            int categoryIndex = Panel.CategoryDropdown.value - 1;
            string category = categoryIndex >= 0 && categoryIndex < BlockHelpCatalog.Categories.Count
                ? BlockHelpCatalog.Categories[categoryIndex] : null;
            var found = BlockHelpCatalog.Search(Panel.SearchInput.text, category);
            var visible = new List<BlockHelpEntry>(found.Count);
            foreach (var entry in found)
                if (!Panel.FavoritesOnly.isOn || preferences.Contains(entry.Type)) visible.Add(entry);
            results = visible;

            if (!visible.Exists(entry => entry.Type == selectedType))
                selectedType = visible.Count == 0 ? null : visible[0].Type;
            Panel.SetResults(results, selectedType);
            RefreshDetails();
        }

        private void SelectResult(int index)
        {
            if (results == null || index < 0 || index >= results.Count) return;
            selectedType = results[index].Type;
            Panel.SetResults(results, selectedType);
            RefreshDetails();
        }

        private void RefreshDetails()
        {
            BlockHelpCatalog.TryGet(selectedType, out var entry);
            Panel.ShowEntry(entry);
            Panel.SetFavorite(entry != null && preferences.Contains(entry.Type));
            Panel.FavoriteButton.interactable = entry != null;
            Panel.ClearSearch.interactable = !string.IsNullOrEmpty(Panel.SearchInput.text);
        }

        private void SelectRelated(int index)
        {
            if (!BlockHelpCatalog.TryGet(selectedType, out var entry) || index < 0 || index >= entry.Related.Length)
                return;
            if (!BlockHelpCatalog.TryGet(entry.Related[index], out var related)) return;
            ResetFilters();
            selectedType = related.Type;
            RefreshResults();
            Panel.EnsureSelectedVisible(selectedType);
        }

        private void ToggleFavorite()
        {
            if (!BlockHelpCatalog.TryGet(selectedType, out var entry)) return;
            preferences.Toggle(entry.Type);
            RefreshResults();
        }

        private void ResetFilters()
        {
            Panel.SearchInput.SetTextWithoutNotify("");
            Panel.CategoryDropdown.SetValueWithoutNotify(0);
            Panel.FavoritesOnly.SetIsOnWithoutNotify(false);
        }
    }
}
