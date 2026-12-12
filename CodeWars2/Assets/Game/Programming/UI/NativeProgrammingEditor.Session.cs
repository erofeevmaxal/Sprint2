namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor
    {
        private bool accumulation;
        private bool editingAllowed;
        private int newestSlot;
        private int renameSlot = -1;
        private string previousSaveName;
        private string previousRenameFeedback;
        private ProgrammingToolsTab renameTools;
        private bool closeToolsAfterRename;

        internal int ProgramCount => UnitButtons.Length;

        internal string ProgramName(int slot) => slot < data.names.Length &&
            !string.IsNullOrWhiteSpace(data.names[slot]) ? data.names[slot] : $"Программа {slot + 1}";

        internal string ProgramSnapshot(int slot)
        {
            if (slot == selected) data.programs[slot] = Snapshot();
            return data.programs[slot];
        }

        private void RenameProgram(int slot, string name)
        {
            if (data.names.Length <= slot) System.Array.Resize(ref data.names, slot + 1);
            data.names[slot] = name;
            UnitButtons[slot].GetComponentInChildren<UnityEngine.UI.Text>().text = name;
            SaveDraft();
        }

        internal void AddProgram() => SetRobotCount(UnitButtons.Length + 1);

        private void BeginRenameProgram(int slot)
        {
            if (renameSlot >= 0) return;
            renameTools = GetComponent<ProgrammingToolsTab>();
            closeToolsAfterRename = !renameTools.Panel.activeSelf;
            renameTools.SetOpen(true);

            renameSlot = slot;
            previousSaveName = SaveName.text;
            previousRenameFeedback = Feedback.text;
            SaveName.SetTextWithoutNotify(ProgramName(slot));
            Feedback.text = "Введи название программы и нажми Enter.";
            SaveName.onEndEdit.AddListener(FinishRenameProgram);
            SaveName.ActivateInputField();
        }

        private void FinishRenameProgram(string name)
        {
            SaveName.onEndEdit.RemoveListener(FinishRenameProgram);
            int slot = renameSlot;
            renameSlot = -1;
            SaveName.SetTextWithoutNotify(previousSaveName);
            Feedback.text = previousRenameFeedback;
            if (closeToolsAfterRename) renameTools.SetOpen(false);

            name = name?.Trim();
            if (isActiveAndEnabled && !SaveName.wasCanceled && !string.IsNullOrEmpty(name) && name != ProgramName(slot))
                RenameProgram(slot, name);
        }

        internal bool IsSelectedProgramLocked => selected < 0 || IsProgramLocked(selected);

        private bool IsProgramLocked(int slot) => accumulation && slot < newestSlot;

        internal void ConfigureRound(int count, bool lockPrevious)
        {
            accumulation = lockPrevious;
            newestSlot = count - 1;
            SetRobotCount(count);
            if (accumulation)
            {
                data.programs[newestSlot] = BlockProgramSave.Empty;
                selected = newestSlot;
                Show();
                SaveDraft();
            }
            ApplyEditing();
        }

        internal void SetEditingAllowed(bool allowed)
        {
            editingAllowed = allowed;
            ApplyEditing();
        }

        private void ApplyEditing()
        {
            bool editable = editingAllowed && !HelpInputBlocked && !IsSelectedProgramLocked;
            BlockInput.interactable = editable;
            BlockInput.blocksRaycasts = editingAllowed && !HelpInputBlocked && selected >= 0;
            Workspace.BlockEditingEnabled = editable;
            NewButton.interactable = editable;
            LoadButton.interactable = editable || (editingAllowed && !HelpInputBlocked && selected < 0 && !accumulation);
        }
    }
}
