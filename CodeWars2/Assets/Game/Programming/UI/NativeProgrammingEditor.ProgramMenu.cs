using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor
    {
        private Button deleteProgramButton;
        private Button menuTab;

        internal RectTransform ProgramTabs { get; private set; }
        internal bool ProgramMenuOpen => menuTab != null;
        internal event Action<int> ProgramDeleted;

        private void OpenProgramMenu(Button tab, PointerEventData eventData)
        {
            int slot = Array.IndexOf(UnitButtons, tab);
            if (!editingAllowed || slot < 0 || IsProgramLocked(slot) || renameSlot >= 0) return;

            var root = (RectTransform)transform;
            if (deleteProgramButton == null)
            {
                deleteProgramButton = Instantiate(UnitButtonPrefab, root);
                deleteProgramButton.GetComponentInChildren<Text>().text = "Удалить";
                deleteProgramButton.onClick.AddListener(DeleteProgram);
            }

            menuTab = tab;
            var rect = (RectTransform)deleteProgramButton.transform;
            rect.anchorMin = rect.anchorMax = root.pivot;
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(104, 32);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, eventData.position,
                eventData.pressEventCamera, out var position);
            rect.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, root.rect.xMin, root.rect.xMax - rect.sizeDelta.x),
                Mathf.Clamp(position.y, root.rect.yMin + rect.sizeDelta.y, root.rect.yMax));
            rect.SetAsLastSibling();
            deleteProgramButton.gameObject.SetActive(true);
        }

        private void UpdateProgramMenu()
        {
            if (!ProgramMenuOpen) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseProgramMenu();
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null || (!mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.wasPressedThisFrame)) return;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)deleteProgramButton.transform,
                    mouse.position.ReadValue(), camera))
                CloseProgramMenu();
        }

        private void CloseProgramMenu()
        {
            menuTab = null;
            if (deleteProgramButton != null) deleteProgramButton.gameObject.SetActive(false);
        }

        private static void CloseProgramTab(Button tab)
        {
            tab.gameObject.SetActive(false);
            Destroy(tab.gameObject);
        }

        private void DeleteProgram()
        {
            int slot = Array.IndexOf(UnitButtons, menuTab);
            CloseProgramMenu();
            if (!editingAllowed || slot < 0 || IsProgramLocked(slot)) return;

            Remember();
            data.RemoveAt(slot);
            history.RemoveSlot(slot, ProgramCount);
            CloseProgramTab(UnitButtons[slot]);
            Array.Copy(UnitButtons, slot + 1, UnitButtons, slot, ProgramCount - slot - 1);
            Array.Resize(ref UnitButtons, ProgramCount - 1);

            if (selected > slot) selected--;
            selected = Mathf.Min(selected, ProgramCount - 1);
            LayoutProgramTabs();
            Show();
            ApplyEditing();
            SaveDraft();
            ProgramDeleted?.Invoke(slot);
        }
    }
}
