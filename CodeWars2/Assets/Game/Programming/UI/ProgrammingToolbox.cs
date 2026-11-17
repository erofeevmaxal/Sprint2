using UBlockly.UGUI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingToolbox : ClassicToolbox
    {
        public Color PanelColor;
        public Color TextColor;

        public override Color GetColorOfBlockView(BlockView view)
        {
            Color color = base.GetColorOfBlockView(view);
            if (color != Color.white) return color;
            return view.Block.OutputConnection == null
                ? new Color(0.21f, 0.36f, 0.46f)
                : new Color(0.40f, 0.27f, 0.37f);
        }

        public void ShowRelated(string label)
        {
            var panel = GetComponentInParent<NativeProgrammingEditor>()?.GetComponentInChildren<ProgrammingToolboxPanel>(true);
            if (panel != null && !gameObject.activeSelf) panel.TogglePanel();
            HideBlockCategory();
            if (mRootList.TryGetValue("context", out var previous))
            {
                foreach (var view in previous.GetComponentsInChildren<BlockView>().Where(view => view.Block.ParentBlock == null).ToArray())
                    view.Dispose();
                Destroy(previous);
                mRootList.Remove("context");
            }
            var types = new List<string>
            {
                "unit_move_to_object", "unit_navigate_to_object", "unit_turn_to", "unit_push_object", "unit_shoot_target",
                "unit_entity_position", "unit_entity_team", "unit_entity_type", "unit_distance"
            };
            if (label == "Постройка") types.AddRange(new[]
            {
                "unit_launch_cannon", "unit_building_available", "unit_building_percent", "unit_building_kind", "unit_building_area"
            });
            mConfig.GetBlockCategory("context").BlockList = types;
            mMenuList["context"].isOn = true;
            ShowBlockCategory("context");
        }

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
