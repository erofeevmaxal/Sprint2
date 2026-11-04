using UBlockly.UGUI;
using UnityEngine.EventSystems;

namespace Sprint2.Programming
{
    public sealed class MapObjectFieldView : FieldInputView
    {
        protected override void OnBindModel()
        {
            base.OnBindModel();
            ShowLabel(mField.GetValue());
        }

        protected override void RegisterTouchEvent()
        {
            m_InputField.readOnly = true;
            var trigger = m_InputField.gameObject.GetComponent<EventTrigger>();
            trigger.triggers.Clear();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => MapObjectPicker.Begin(mField));
            trigger.triggers.Add(click);
        }

        protected override void OnValueChanged(string value)
        {
            ShowLabel(value);
            UpdateLayout(XY);
        }

        private void ShowLabel(string value)
        {
            int separator = value.IndexOf('|');
            m_InputField.text = separator >= 0 ? value.Substring(separator + 1) : "Выбрать на карте";
        }
    }
}
