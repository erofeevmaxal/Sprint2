using System.Collections.Generic;
using Sprint2.Presentation.Simulation;
using Sprint2.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming.Help
{
    [DefaultExecutionOrder(-100)]
    public sealed partial class BlockHelpController : MonoBehaviour
    {
        public BlockHelpPanel Panel;
        public BlockHelpTooltip Tooltip;
        public Button OpenButton;
        public NativeProgrammingEditor Editor;
        public TutorialController Tutorial;
        public MatchControlsView MatchControls;

        private readonly List<Behaviour> suspended = new();
        private BlockHelpPreferences preferences;
        private IReadOnlyList<BlockHelpEntry> results;
        private string selectedType;
        private string requestedType;
        private int requestedFrame = -1;
        private bool opened;
        private bool resumeTutorial;
        private bool wired;

        public bool IsOpen => opened;

        private void Awake()
        {
            preferences = new BlockHelpPreferences();
            preferences.Load();
            BindSearch();
            OpenButton.onClick.AddListener(() => Open());
            Panel.Close.onClick.AddListener(Close);
            Panel.FavoriteButton.onClick.AddListener(ToggleFavorite);
            Panel.gameObject.SetActive(false);
            Tooltip.Hide();
            MatchControls.ConfigureBlockHelpInput(Panel.Rect, (RectTransform)OpenButton.transform);
            CacheHeaderLayout();
            wired = true;
        }

        public void Open(string type = null)
        {
            if (!Editor.IsInitialized) return;
            requestedType = type;
            requestedFrame = Time.frameCount;
        }

        private void OpenNow()
        {
            requestedFrame = -1;
            if (!opened)
            {
                resumeTutorial = Tutorial != null && Tutorial.IsOpen;
                if (Tutorial != null) Tutorial.Close();
                opened = true;
                MatchControls.CancelDeploymentDrag();
                foreach (var dialog in GetComponentInParent<Canvas>().GetComponentsInChildren<UBlockly.UGUI.BaseDialog>())
                    dialog.Close(false);
                EventSystem.current?.SetSelectedGameObject(null);
                foreach (var dropdown in Editor.GetComponentsInChildren<Dropdown>())
                    dropdown.Hide();
                Editor.SetHelpInputBlocked(true);
                Suspend<ProgrammingCanvasPan>();
                Suspend<ProgrammingWorkspaceZoom>();
                Suspend<ArenaViewportNavigation>();
                Suspend<ProgrammingSplitter>();
                Suspend<SimulationDebugConsole>();
                Panel.gameObject.SetActive(true);
                Panel.transform.SetAsLastSibling();
            }
            Tooltip.Hide();
            if (BlockHelpCatalog.TryGet(requestedType, out var entry))
            {
                ResetFilters();
                selectedType = entry.Type;
            }
            RefreshResults();
            Panel.ApplyLayout();
            if (entry != null) Panel.EnsureSelectedVisible(entry.Type);
            Panel.SearchInput.ActivateInputField();
        }

        public void Close() => Close(true);

        internal void CloseForTutorial() => Close(false);

        private void Close(bool restoreTutorial)
        {
            requestedFrame = -1;
            bool resume = restoreTutorial && resumeTutorial;
            resumeTutorial = false;
            if (!opened) return;
            opened = false;
            Panel.CategoryDropdown.Hide();
            Panel.gameObject.SetActive(false);
            Tooltip.Hide();
            EventSystem.current?.SetSelectedGameObject(null);
            if (Editor != null) Editor.SetHelpInputBlocked(false);
            if (MatchControls != null) MatchControls.CancelDeploymentDrag();
            foreach (var behaviour in suspended)
                if (behaviour != null) behaviour.enabled = true;
            suspended.Clear();
            ResetHover();
            if (resume && Tutorial != null && Tutorial.isActiveAndEnabled) Tutorial.Open();
        }

        private void Suspend<T>() where T : Behaviour
        {
            foreach (var behaviour in GetComponentsInChildren<T>(true))
            {
                if (!behaviour.enabled) continue;
                suspended.Add(behaviour);
                behaviour.enabled = false;
            }
        }

        private void Update()
        {
            OpenButton.interactable = Editor.IsInitialized;
            if (requestedFrame >= 0 && Time.frameCount > requestedFrame && PointerIsIdle()) OpenNow();
            var keyboard = Keyboard.current;
            if (opened)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
                return;
            }

            UpdateHover();
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame && PointerIsIdle()
                && !EditingText() && !HasFieldDialog())
                Open(HoveredEntry()?.Type);
        }

        private void LateUpdate()
        {
            ApplyHeaderLayout();
            if (opened) Panel.ApplyLayout();
        }

        private static bool PointerIsIdle()
        {
            var mouse = Mouse.current;
            return mouse == null || (!mouse.leftButton.isPressed && !mouse.middleButton.isPressed
                && !mouse.rightButton.isPressed && !mouse.leftButton.wasReleasedThisFrame
                && !mouse.middleButton.wasReleasedThisFrame && !mouse.rightButton.wasReleasedThisFrame);
        }

        private static bool EditingText()
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            return selected != null && selected.GetComponentInParent<InputField>() is { isFocused: true };
        }

        private bool HasFieldDialog() => GetComponentInParent<Canvas>().GetComponentInChildren<UBlockly.UGUI.BaseDialog>() != null;

        private void OnDisable()
        {
            if (!wired) return;
            Close(false);
            Tooltip.Hide();
            RestoreHeaderLayout();
        }
    }
}
