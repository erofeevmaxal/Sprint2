using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static partial class BlockHelpAssets
    {
        private static Text Label(string name, Transform parent, string text, int size, Color color)
        {
            var label = StartMenuAssets.Label(name, parent, text, size, Vector2.zero, Vector2.zero, color);
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            return label;
        }

        private static Button MakeButton(string name, Transform parent, string caption, int fontSize = 13)
        {
            var button = ProgrammingUiStyle.Button(name, parent, caption, fontSize);
            DisableNavigation(button);
            button.GetComponentInChildren<Text>().supportRichText = false;
            return button;
        }

        private static InputField MakeSearch(Transform parent)
        {
            var root = DefaultControls.CreateInputField(new DefaultControls.Resources());
            root.name = "Search";
            root.transform.SetParent(parent, false);
            var input = root.GetComponent<InputField>();
            input.image.color = ProgrammingUiStyle.Panel;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 120;
            StyleTexts(root, 14);
            var placeholder = (Text)input.placeholder;
            placeholder.text = "Найти команду или действие…";
            placeholder.color = ProgrammingUiStyle.Muted;
            input.textComponent.color = ProgrammingUiStyle.Ink;
            DisableNavigation(input);
            return input;
        }

        private static Dropdown MakeCategories(Transform parent)
        {
            var root = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            root.name = "Categories";
            root.transform.SetParent(parent, false);
            var dropdown = root.GetComponent<Dropdown>();
            dropdown.image.color = ProgrammingUiStyle.Panel;
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("Все категории"));
            dropdown.RefreshShownValue();
            StyleTexts(root, 13);
            dropdown.template.GetComponent<Image>().color = ProgrammingUiStyle.Panel;
            var item = dropdown.template.GetComponentInChildren<Toggle>(true);
            item.targetGraphic.color = ProgrammingUiStyle.Background;
            item.graphic.color = ProgrammingUiStyle.Accent;
            var arrow = root.transform.Find("Arrow");
            arrow.GetComponent<Image>().enabled = false;
            var caption = Label("Chevron", arrow, "▼", 12, ProgrammingUiStyle.Muted);
            caption.alignment = TextAnchor.MiddleCenter;
            ProgrammingUiStyle.Fill(caption.rectTransform);
            // Dropdown.Show wires option toggles explicitly; its root and scrollbar must not search outside the modal.
            foreach (var selectable in root.GetComponentsInChildren<Selectable>(true)) DisableNavigation(selectable);
            return dropdown;
        }

        private static Toggle MakeFavorites(Transform parent)
        {
            var root = DefaultControls.CreateToggle(new DefaultControls.Resources());
            root.name = "FavoritesOnly";
            root.transform.SetParent(parent, false);
            var toggle = root.GetComponent<Toggle>();
            toggle.isOn = false;
            toggle.targetGraphic.color = ProgrammingUiStyle.Line;
            toggle.graphic.color = ProgrammingUiStyle.Accent;
            StyleTexts(root, 12);
            root.GetComponentInChildren<Text>().text = "Только избранное";
            DisableNavigation(toggle);
            return toggle;
        }

        private static void DisableNavigation(Selectable selectable) =>
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };

        private static ScrollRect MakeScroll(string name, Transform parent, out RectTransform content)
        {
            var image = ProgrammingUiStyle.Box(name, parent, ProgrammingUiStyle.Work);
            image.raycastTarget = true;
            image.canvasRenderer.cullTransparentMesh = false;
            image.gameObject.AddComponent<RectMask2D>();
            var scroll = image.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = image.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28;
            content = ProgrammingUiStyle.Rect("Content", image.transform);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            return scroll;
        }

        private static void StyleTexts(GameObject root, int size)
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = size;
                text.color = ProgrammingUiStyle.Ink;
                text.supportRichText = false;
                text.raycastTarget = false;
            }
        }
    }
}
