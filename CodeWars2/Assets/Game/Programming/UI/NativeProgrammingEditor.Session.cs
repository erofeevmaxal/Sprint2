namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor
    {
        private bool accumulation;
        private bool editingAllowed;
        private int newestSlot;
        private int renameSlot = -1;
        private string previousSaveName;

        internal int ProgramCount => UnitButtons.Length;

        internal string ProgramName(int slot) => slot < data.names.Length &&
            !string.IsNullOrWhiteSpace(data.names[slot]) ? data.names[slot] : $"Программа {slot + 1}";

        internal string ProgramSnapshot(int slot)
        {
            if (slot == selected) data.programs[slot] = Snapshot();
            return data.programs[slot];
        }

        internal void RenameProgram(int slot, string name)
        {
            if (data.names.Length <= slot) System.Array.Resize(ref data.names, slot + 1);
            data.names[slot] = name.Trim();
            ApplyEditing();
            SaveDraft();
        }

        internal void AddProgram() => SetRobotCount(UnitButtons.Length + 1);

        internal void BeginRenameProgram(int slot)
        {
            if (renameSlot >= 0) return;
            renameSlot = slot;
            previousSaveName = SaveName.text;
            SaveName.text = ProgramName(slot);
            Feedback.text = "Введи название программы и нажми Enter.";
            SaveName.onEndEdit.AddListener(FinishRenameProgram);
            SaveName.ActivateInputField();
        }

        private void FinishRenameProgram(string name)
        {
            SaveName.onEndEdit.RemoveListener(FinishRenameProgram);
            int slot = renameSlot;
            renameSlot = -1;
            SaveName.text = previousSaveName;
            if (!string.IsNullOrWhiteSpace(name)) RenameProgram(slot, name);
        }

        internal bool IsSelectedProgramLocked => IsProgramLocked(selected);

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
            bool editable = editingAllowed && !IsSelectedProgramLocked;
            BlockInput.interactable = editable;
            BlockInput.blocksRaycasts = editingAllowed;
            Workspace.BlockEditingEnabled = editable;
            NewButton.interactable = LoadButton.interactable = editable;
            for (int i = 0; i < UnitButtons.Length; i++)
                UnitButtons[i].GetComponentInChildren<UnityEngine.UI.Text>().text = ProgramName(i);
        }
    }
}
