namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor
    {
        private bool accumulation;
        private bool editingAllowed;
        private int newestSlot;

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
            NewButton.interactable = ExampleButton.interactable = LoadButton.interactable = editable;
            for (int i = 0; i < UnitButtons.Length; i++)
                UnitButtons[i].GetComponentInChildren<UnityEngine.UI.Text>().text = IsProgramLocked(i)
                    ? $"Робот {i + 1} · зафиксирован" : $"Робот {i + 1}";
        }
    }
}
