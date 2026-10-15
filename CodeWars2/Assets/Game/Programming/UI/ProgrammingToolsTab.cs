using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingToolsTab : MonoBehaviour
    {
        public GameObject Panel;
        public RectTransform WorkspaceArea;
        public Button Toggle;
        public Button MenuButton;
        public Text Caption;

        private void Awake()
        {
            Toggle.onClick.AddListener(() => SetOpen(!Panel.activeSelf));
            SetOpen(false);
        }

        private void SetOpen(bool open)
        {
            Panel.SetActive(open);
            float height = ((RectTransform)Panel.transform).rect.height;
            WorkspaceArea.offsetMax = new Vector2(0, open ? -36 - height : -36);
            Caption.text = open ? "Инструменты ▲" : "Инструменты ▼";
        }
    }
}
