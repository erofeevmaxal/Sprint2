using Sprint2.Programming.Model;
using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class MapObjectFieldView : FieldView
    {
        [SerializeField] private Button m_Button;
        [SerializeField] private Text m_Label;

        private MapObjectPicker picker;
        private MapReference reference;
        private string savedLabel;
        private string replacementLabel;

        internal bool CanPick => isActiveAndEnabled && mField != null && m_Button.IsInteractable();

        private void Start()
        {
            var menu = GetComponentInParent<ProgrammingMenu>();
            if (menu != null) picker = menu.GetComponentInChildren<MapObjectPicker>(true);
        }

        protected override void SetComponents() { }

        protected override void OnBindModel()
        {
            ReadReference(mField.GetValue());
            m_Label.text = savedLabel;
        }

        protected override void OnUnBindModel() => m_Button.onClick.RemoveListener(BeginSelection);

        protected override void RegisterTouchEvent() => m_Button.onClick.AddListener(BeginSelection);

        protected override void OnValueChanged(string value)
        {
            ReadReference(value);
            ShowLabel(savedLabel);
        }

        protected override Vector2 CalculateSize() => new Vector2(
            m_Label.CalculateTextWidth(m_Label.text) + m_Label.rectTransform.offsetMin.x - m_Label.rectTransform.offsetMax.x,
            BlockViewSettings.Get().ContentHeight);

        private void BeginSelection()
        {
            if (!CanPick || mSourceBlockView.InToolbox) return;
            var menu = GetComponentInParent<ProgrammingMenu>();
            if (menu == null) return;
            picker = menu.GetComponentInChildren<MapObjectPicker>(true);
            if (picker == null) return;

            var toolbox = menu.Editor.GetComponent<ProgrammingToolboxPanel>();
            if (toolbox.IsOpen) toolbox.TogglePanel();
            if (!picker.isActiveAndEnabled) menu.ShowSplit();
            picker.Begin(this);
            ShowLabel("Укажи на карте");
        }

        private void Update()
        {
            if (mField == null || picker == null || picker.IsPicking(this)) return;
            ShowLabel(reference.Kind == MapReferenceKind.Object && picker.IsReferenceMissing(reference.Id)
                ? replacementLabel : savedLabel);
        }

        private void ShowLabel(string label)
        {
            if (m_Label.text == label) return;
            m_Label.text = label;
            UpdateLayout(XY);
        }

        private void ReadReference(string value)
        {
            int separator = value.IndexOf('|');
            reference = MapReference.Read(mField.SourceBlock.Type, value);
            string name = separator >= 0 ? value.Substring(separator + 1) : $"№{reference.Id}";
            savedLabel = reference.Kind == MapReferenceKind.None ? MapReference.Empty : name + " · Сменить";
            replacementLabel = $"№{reference.Id} отсутствует · Сменить";
        }
    }
}
