using Sprint2.Programming.Help;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static partial class BlockHelpAssets
    {
        private static GameObject CreatePanel()
        {
            var backdrop = ProgrammingUiStyle.Box("BlockHelpPanel", null, new Color(0, 0, 0, 0.72f));
            backdrop.raycastTarget = true;
            backdrop.rectTransform.sizeDelta = new Vector2(1280, 800);
            var panel = backdrop.gameObject.AddComponent<BlockHelpPanel>();
            panel.Window = ProgrammingUiStyle.Box("Window", backdrop.transform, ProgrammingUiStyle.Background).rectTransform;
            panel.HeaderTitle = Label("HeaderTitle", panel.Window, "Справочник команд", 24, ProgrammingUiStyle.Ink);
            panel.HeaderTitle.resizeTextForBestFit = true;
            panel.HeaderTitle.resizeTextMinSize = 16;
            panel.HeaderTitle.resizeTextMaxSize = 24;
            panel.Close = MakeButton("Close", panel.Window, "×", 24);
            panel.SearchInput = MakeSearch(panel.Window);
            panel.ClearSearch = MakeButton("ClearSearch", panel.Window, "×", 20);
            panel.CategoryDropdown = MakeCategories(panel.Window);
            panel.FavoritesOnly = MakeFavorites(panel.Window);
            panel.ResultCount = Label("ResultCount", panel.Window, "Найдено: " + BlockHelpCatalog.All.Count, 12, ProgrammingUiStyle.Muted);
            panel.ListScroll = MakeScroll("Results", panel.Window, out var results);
            panel.EmptyResults = Label("EmptyResults", panel.ListScroll.transform, "Ничего не найдено.\nПопробуй другое слово или сбрось фильтры.", 14, ProgrammingUiStyle.Muted);
            panel.EmptyResults.alignment = TextAnchor.MiddleCenter;
            panel.EmptyResults.gameObject.SetActive(false);
            panel.Results = new Button[BlockHelpCatalog.All.Count];
            for (int i = 0; i < panel.Results.Length; i++)
            {
                panel.Results[i] = MakeButton("Result" + i, results, BlockHelpCatalog.All[i].Title, 13);
                var label = panel.Results[i].GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(12, 4);
                label.rectTransform.offsetMax = new Vector2(-12, -4);
                panel.Results[i].gameObject.AddComponent<LayoutElement>().preferredHeight = 48;
            }

            panel.DetailsScroll = MakeScroll("Details", panel.Window, out var details);
            details.GetComponent<VerticalLayoutGroup>().spacing = 14;
            panel.DetailsTitle = Label("Title", details, "Выбери команду", 24, ProgrammingUiStyle.Ink);
            panel.DetailsTitle.fontStyle = FontStyle.Bold;
            panel.Category = Label("Category", details, "", 12, ProgrammingUiStyle.Muted);
            panel.FavoriteButton = MakeButton("Favorite", details, "☆ В избранное", 13);
            panel.FavoriteButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
            panel.ValueType = Label("ValueType", details, "", 13, ProgrammingUiStyle.Accent);
            panel.Summary = Label("Summary", details, "", 16, ProgrammingUiStyle.Ink);
            panel.Usage = Label("Usage", details, "", 14, ProgrammingUiStyle.Ink);
            panel.Example = Label("Example", details, "", 14, ProgrammingUiStyle.Accent);
            panel.Notes = Label("Notes", details, "", 14, ProgrammingUiStyle.Muted);
            panel.RelatedHeading = Label("RelatedHeading", details, "Связанные команды", 14, ProgrammingUiStyle.Muted);
            panel.Related = new Button[4];
            for (int i = 0; i < panel.Related.Length; i++)
            {
                panel.Related[i] = MakeButton("Related" + i, details, "Команда", 13);
                panel.Related[i].gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
                panel.Related[i].gameObject.SetActive(false);
            }
            panel.RelatedHeading.gameObject.SetActive(false);
            panel.ApplyLayout();
            return SaveView(backdrop.gameObject, PanelPath);
        }

        private static GameObject CreateTooltip()
        {
            var face = ProgrammingUiStyle.Box("BlockHelpTooltip", null, ProgrammingUiStyle.Panel);
            face.raycastTarget = false;
            face.rectTransform.pivot = new Vector2(0, 1);
            face.rectTransform.sizeDelta = new Vector2(340, 180);
            var group = face.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            var tooltip = face.gameObject.AddComponent<BlockHelpTooltip>();
            tooltip.Title = Label("Title", face.transform, "Название команды", 16, ProgrammingUiStyle.Accent);
            tooltip.Title.fontStyle = FontStyle.Bold;
            tooltip.Summary = Label("Summary", face.transform, "Краткое описание команды.", 14, ProgrammingUiStyle.Ink);
            tooltip.ValueType = Label("ValueType", face.transform, "", 12, ProgrammingUiStyle.Muted);
            tooltip.Hint = Label("Hint", face.transform, "F1 — подробнее", 12, ProgrammingUiStyle.Muted);
            foreach (var graphic in face.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            return SaveView(face.gameObject, TooltipPath);
        }
    }
}
