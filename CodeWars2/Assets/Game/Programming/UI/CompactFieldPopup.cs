using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Programming
{
    public sealed class CompactFieldPopup : MonoBehaviour
    {
        public RectTransform Panel;

        private void Start()
        {
            var root = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var screenPoint = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, camera, out var point);
            var bounds = root.rect;
            var menu = canvas.GetComponent<ProgrammingMenu>();
            if (menu != null)
            {
                var corners = new Vector3[4];
                ((RectTransform)menu.Editor.transform).GetWorldCorners(corners);
                var minimum = root.InverseTransformPoint(corners[0]);
                var maximum = root.InverseTransformPoint(corners[2]);
                bounds = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            }
            Panel.sizeDelta = Vector2.Min(Panel.sizeDelta, bounds.size - Vector2.one * 16);
            point.x = Mathf.Clamp(point.x + 8, bounds.xMin + 8, bounds.xMax - Panel.rect.width - 8);
            point.y = Mathf.Clamp(point.y - 8, bounds.yMin + Panel.rect.height + 8, bounds.yMax - 8);
            Panel.localPosition = point;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                GetComponent<BaseDialog>().Close(false);
        }
    }
}
