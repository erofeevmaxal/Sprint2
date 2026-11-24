using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UBlockly;
using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgramBlockSelection : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public RectTransform SelectionFrame;
        private readonly HashSet<string> selected = new();
        private readonly List<RaycastResult> hits = new();
        private Vector2 start;
        private bool selecting;
        private string lastClipboard;
        private int pasteCount;
        private int deletedAt = -1;

        internal bool HandlesDelete => deletedAt == Time.frameCount || selected.Any(id => Editor.Workspace.Workspace.GetBlockById(id) != null);

        private void Update()
        {
            if (!Editor.CanSelectBlocks) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;
            bool control = keyboard.ctrlKey.isPressed;
            var focus = EventSystem.current?.currentSelectedGameObject;
            bool editingText = focus != null && focus.GetComponentInParent<InputField>() is { isFocused: true };

            if (!editingText && control)
            {
                if (keyboard.cKey.wasPressedThisFrame) Copy();
                if (Editor.CanEditBlocks)
                {
                    if (keyboard.xKey.wasPressedThisFrame) { Copy(); DeleteSelection(); }
                    if (keyboard.vKey.wasPressedThisFrame) Paste();
                    if (keyboard.zKey.wasPressedThisFrame) { Clear(); Editor.UndoBlocks(); }
                }
            }

            if (!editingText && Editor.CanEditBlocks && keyboard.deleteKey.wasPressedThisFrame) DeleteSelection();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                hits.Clear();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() }, hits);
                var hit = hits.FirstOrDefault().gameObject;
                var view = hit == null ? null : hit.GetComponentInParent<BlockView>();
                if (view != null && !view.InToolbox)
                {
                    if (!control && !selected.Contains(view.Block.ID)) Clear();
                    if (control && selected.Contains(view.Block.ID)) selected.Remove(view.Block.ID);
                    else selected.Add(view.Block.ID);
                }
                else if (hit != null && hit.GetComponentInParent<Selectable>() == null &&
                    hit.transform.IsChildOf(Editor.Workspace.CodingArea.GetComponentInParent<ScrollRect>().transform))
                {
                    if (!control) Clear();
                    start = mouse.position.ReadValue();
                    selecting = true;
                }
                else if (hit != null && !hit.transform.IsChildOf(Editor.transform)) Clear();
            }

            if (selecting) DrawFrame(mouse.position.ReadValue());
            if (selecting && mouse.leftButton.wasReleasedThisFrame)
            {
                Vector2 end = mouse.position.ReadValue();
                var rectangle = Rect.MinMaxRect(Mathf.Min(start.x, end.x), Mathf.Min(start.y, end.y),
                    Mathf.Max(start.x, end.x), Mathf.Max(start.y, end.y));
                if (rectangle.width > 5 && rectangle.height > 5)
                    foreach (var block in Editor.Workspace.Workspace.BlockDB.Values)
                    {
                        var view = Editor.Workspace.GetBlockView(block);
                        if (view != null && !view.InToolbox && rectangle.Contains(RectTransformUtility.WorldToScreenPoint(
                            BlocklyUI.UICanvas.worldCamera, view.ViewTransform.position))) selected.Add(block.ID);
                    }
                selecting = false;
                SelectionFrame.gameObject.SetActive(false);
            }
            UpdateOutlines();
        }

        private void DrawFrame(Vector2 point)
        {
            SelectionFrame.gameObject.SetActive(true);
            var parent = (RectTransform)SelectionFrame.parent;
            var camera = BlocklyUI.UICanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, start, camera, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, camera, out var b);
            SelectionFrame.anchoredPosition = Vector2.Min(a, b);
            SelectionFrame.sizeDelta = new Vector2(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        private IEnumerable<Block> Roots() => Editor.Workspace.Workspace.BlockDB.Values
            .Where(block => selected.Contains(block.ID) && !HasSelectedParent(block)).ToArray();

        private bool HasSelectedParent(Block block)
        {
            for (var parent = block.ParentBlock; parent != null; parent = parent.ParentBlock)
                if (selected.Contains(parent.ID)) return true;
            return false;
        }

        private void Copy()
        {
            var xml = new XElement("xml");
            float minimum = float.PositiveInfinity;
            float maximum = float.NegativeInfinity;
            foreach (var block in Roots())
            {
                var view = Editor.Workspace.GetBlockView(block);
                Vector2 position = Editor.Workspace.CodingArea.InverseTransformPoint(view.ViewTransform.position);
                var node = XElement.Parse(UBlockly.Xml.BlockToDomWithXY(block, true).OuterXml);
                node.SetAttributeValue("x", Mathf.RoundToInt(position.x));
                node.SetAttributeValue("y", Mathf.RoundToInt(position.y));
                xml.Add(node);
                minimum = Mathf.Min(minimum, position.x);
                maximum = Mathf.Max(maximum, position.x + view.Size.x);
            }
            if (!xml.HasElements) return;
            xml.SetAttributeValue("pasteOffset", Mathf.CeilToInt(maximum - minimum + 24));
            GUIUtility.systemCopyBuffer = xml.ToString();
            lastClipboard = null;
        }

        private void DeleteSelection()
        {
            var roots = Roots().Where(block => block.Deletable).ToArray();
            if (roots.Length == 0) return;
            deletedAt = Time.frameCount;
            Editor.CaptureBlockEdit();
            foreach (var block in roots) Editor.Workspace.GetBlockView(block).Dispose();
            Clear();
            Editor.CaptureBlockEdit();
        }

        private void Paste()
        {
            string clipboard = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrWhiteSpace(clipboard) || !clipboard.TrimStart().StartsWith("<xml")) return;
            XElement document;
            try { document = XElement.Parse(clipboard); }
            catch (System.Xml.XmlException) { return; }
            if (document.Descendants("block").Any(block => !BlockFactory.Instance.GetAllBlockDefinitions().ContainsKey((string)block.Attribute("type") ?? ""))) return;
            Editor.CaptureBlockEdit();
            Clear();
            if (clipboard != lastClipboard)
            {
                lastClipboard = clipboard;
                pasteCount = 0;
            }
            pasteCount++;
            int offset = int.TryParse((string)document.Attribute("pasteOffset"), out int savedOffset) ? savedOffset : 30;
            foreach (var block in document.Descendants("block")) block.Attribute("id")?.Remove();
            var pasted = UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(document.ToString()), Editor.Workspace.Workspace);
            foreach (string id in pasted)
            {
                var model = Editor.Workspace.Workspace.GetBlockById(id);
                model.XY += new Vector2(offset * pasteCount, 0);
                Editor.Workspace.BuildBlockView(model);
                selected.Add(model.ID);
            }
            Editor.CaptureBlockEdit();
        }

        private void UpdateOutlines()
        {
            foreach (var block in Editor.Workspace.Workspace.BlockDB.Values)
            {
                var view = Editor.Workspace.GetBlockView(block);
                if (view == null || view.InToolbox) continue;
                var outline = view.GetComponent<Outline>();
                if (outline == null) continue;
                bool active = selected.Contains(block.ID);
                outline.effectColor = active ? new Color(1, 0.94f, 0.35f) : new Color(0.04f, 0.06f, 0.04f, 0.3f);
                outline.effectDistance = active ? new Vector2(2, -2) : new Vector2(0.6f, -0.6f);
            }
        }

        private void Clear() { selected.Clear(); UpdateOutlines(); }

        internal void ResetSelection()
        {
            selecting = false;
            selected.Clear();
            if (SelectionFrame != null) SelectionFrame.gameObject.SetActive(false);
        }

        private void OnDisable() => ResetSelection();
    }
}
