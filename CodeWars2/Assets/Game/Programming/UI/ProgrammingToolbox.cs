using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingToolbox : ClassicToolbox
    {
        public Color PanelColor;
        public Color TextColor;

        protected override void OnPickBlockView()
        {
            // Keep the selected category open while dragging a block into the workspace.
        }

        protected override void BuildMenu()
        {
            base.BuildMenu();
            foreach (var pair in mMenuList)
            {
                var item = pair.Value;
                Color category = mConfig.GetBlockCategory(pair.Key).Color;
                item.GetComponent<Image>().color = PanelColor;
                item.transform.Find("ColorBg").GetComponent<Image>().color = Color.Lerp(PanelColor, category, 0.3f);
                item.transform.Find("ColorTip").GetComponent<Image>().color = category;
                item.GetComponentInChildren<Text>().color = TextColor;
            }
        }

        private void LateUpdate()
        {
            if (!m_BlockScrollList.activeSelf) return;
            var scroll = m_BlockScrollList.GetComponent<ScrollRect>();
            float available = ((RectTransform)transform.parent).rect.width - ((RectTransform)transform).rect.width - 12;
            float preferred = LayoutUtility.GetPreferredWidth(scroll.content);
            ((RectTransform)m_BlockScrollList.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Min(preferred, Mathf.Max(1, available)));
            scroll.horizontal = preferred > available;
        }
    }
}
