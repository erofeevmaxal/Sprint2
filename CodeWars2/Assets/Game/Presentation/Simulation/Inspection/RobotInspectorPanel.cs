using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Simulation.Inspection
{
    public sealed class RobotInspectorPanel : MonoBehaviour
    {
        public Text Title;
        public Text Program;
        public Text Command;
        public Text Status;
        public Text LastResult;
        public Text Variables;
        public Text Notice;
        public Button Close;
        public Button Help;
        public ScrollRect DetailsScroll;

        public RectTransform Rect => (RectTransform)transform;

        public void ApplyLayout(float width, float height)
        {
            Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(1, width));
            Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(1, height));
        }
    }
}
