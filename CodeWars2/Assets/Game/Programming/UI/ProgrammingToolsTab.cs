using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingToolsTab : MonoBehaviour
    {
        public GameObject Panel;
        public Button Toggle;
        public Button Dismiss;
        public Text Caption;

        private void Awake()
        {
            Toggle.onClick.AddListener(() => SetOpen(!Panel.activeSelf));
            Dismiss.onClick.AddListener(() => SetOpen(false));
            SetOpen(false);
        }

        internal void SetOpen(bool open)
        {
            Panel.SetActive(open);
            Dismiss.gameObject.SetActive(open);
            Caption.text = "Файл";
        }

        private void OnDisable() => SetOpen(false);
    }
}
