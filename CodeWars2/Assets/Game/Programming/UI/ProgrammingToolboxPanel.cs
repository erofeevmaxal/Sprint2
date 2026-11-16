using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingToolboxPanel : MonoBehaviour
    {
        public ClassicToolbox Toolbox;
        public ScrollRect Scroll;
        public Button Toggle;
        public Text Caption;

        private bool open = true;

        public bool IsOpen => open;

        private void Awake()
        {
            Toggle.onClick.AddListener(TogglePanel);
            UpdateToggle();
        }

        public void TogglePanel()
        {
            open = !open;
            Toolbox.HideBlockCategory();
            var rect = (RectTransform)Toolbox.transform;
            rect.anchoredPosition = new Vector2(open ? 0 : rect.rect.width, 0);
            Toolbox.gameObject.SetActive(open);
            Scroll.GetComponent<RectTransform>().offsetMax = new Vector2(open ? -rect.rect.width : 0, 0);
            UpdateToggle();
        }

        private void UpdateToggle()
        {
            Caption.text = open ? "›" : "‹";
            var rect = (RectTransform)Toggle.transform;
            float width = ((RectTransform)Toolbox.transform).rect.width;
            rect.anchoredPosition = new Vector2(open ? -width - 18 : -18, -24);
        }
    }
}
