using Sprint2.Presentation.Menu;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.StartMenuAssets;

namespace Sprint2.Editor
{
    internal static class StartMenuAddressField
    {
        internal static void Create(StartMenuView menu)
        {
            var panel = menu.ConnectionPanel.transform;
            var caption = Label("AddressLabel", panel, "IP-адрес хоста", 14,
                new Vector2(440, 22), new Vector2(0, 19), Ink);
            caption.alignment = TextAnchor.MiddleLeft;

            var border = Image("HostAddress", panel, new Vector2(440, 50),
                new Vector2(0, -20), Selected, StartMenuSprites.Rounded);
            border.raycastTarget = true;
            var face = Image("Face", border.transform, Vector2.zero, Vector2.zero, Panel, StartMenuSprites.Rounded);
            Stretch(face.rectTransform, 2);
            var text = Label("Text", border.transform, "", 20, Vector2.zero, Vector2.zero, Ink);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.supportRichText = false;
            Stretch(text.rectTransform, 14);
            text.rectTransform.offsetMin = new Vector2(14, 6);
            text.rectTransform.offsetMax = new Vector2(-14, -6);

            var field = border.gameObject.AddComponent<InputField>();
            field.targetGraphic = border;
            field.textComponent = text;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 15;
            field.customCaretColor = true;
            field.caretColor = Ink;
            field.caretWidth = 2;
            field.selectionColor = new Color(0.36f, 0.64f, 0.48f, 0.65f);
            field.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            var colors = field.colors;
            colors.selectedColor = Accent;
            colors.highlightedColor = Accent;
            field.colors = colors;
            menu.HostAddress = field;
        }
    }
}
