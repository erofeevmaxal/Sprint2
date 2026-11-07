using Sprint2.Programming;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class ProgramRequestAssets
    {
        internal static void Configure(Transform image)
        {
            if (image.GetComponent<ProgramRequestView>() != null) return;

            var view = image.gameObject.AddComponent<ProgramRequestView>();
            var panel = Rect("ProgramRequests", image);
            Fill(panel);
            view.Panel = panel.gameObject;
            view.Rings = new RequestCooldownRing[2];
            view.Captions = new Text[2];

            for (int i = 0; i < 2; i++)
            {
                var background = Box($"Robot {i + 1} Request", panel, Panel);
                background.sprite = Rounded;
                background.type = Image.Type.Sliced;
                background.raycastTarget = false;
                var rect = background.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(i, 0);
                rect.pivot = new Vector2(i, 0);
                rect.anchoredPosition = new Vector2(i == 0 ? 10 : -10, 10);
                rect.sizeDelta = new Vector2(125, 36);

                var ring = Rect("Cooldown", rect).gameObject.AddComponent<RequestCooldownRing>();
                ring.raycastTarget = false;
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0, 0.5f);
                ring.rectTransform.anchoredPosition = new Vector2(20, 0);
                ring.rectTransform.sizeDelta = new Vector2(26, 26);
                var caption = MenuAssets.Label("Action", rect, i == 0 ? "ЛКМ" : "ПКМ", 13, Vector2.zero, Vector2.zero, Ink);
                Fill(caption.rectTransform);
                caption.rectTransform.offsetMin = new Vector2(38, 0);
                caption.alignment = TextAnchor.MiddleLeft;
                caption.raycastTarget = false;
                view.Rings[i] = ring;
                view.Captions[i] = caption;
            }
            panel.gameObject.SetActive(false);
        }
    }
}
