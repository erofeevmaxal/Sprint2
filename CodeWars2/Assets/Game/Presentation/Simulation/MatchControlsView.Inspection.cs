using Sprint2.Match;
using Sprint2.Presentation.Simulation.Inspection;
using Sprint2.Programming.Help;
using Sprint2.Robots;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        public RobotInspectorPanel InspectorPanel;
        public Text InspectorHint;

        private readonly RobotInspectorReader inspectorReader = new();
        private Entity inspectedRobot;
        private RobotInspectorDetails inspectorDetails;
        private float nextInspection;
        private string comparedAssignment;
        private string comparedDocument;
        private bool inspectedProgramMatches;

        private void InitializeInspector()
        {
            if (InspectorPanel == null) return;
            InspectorPanel.Close.onClick.AddListener(CloseInspector);
            InspectorPanel.Help.onClick.AddListener(OpenInspectedCommandHelp);
        }

        private void DisposeInspector()
        {
            if (InspectorPanel == null) return;
            InspectorPanel.Close.onClick.RemoveListener(CloseInspector);
            InspectorPanel.Help.onClick.RemoveListener(OpenInspectedCommandHelp);
        }

        private void CloseInspector()
        {
            CancelDeploymentDrag();
            ClearInspection();
        }

        private void ClearInspection()
        {
            inspectedRobot = Entity.Null;
            inspectorDetails = null;
            comparedAssignment = comparedDocument = null;
            inspectedProgramMatches = inspectionPointerDown = false;
            nextInspection = 0;
            if (InspectorPanel != null) InspectorPanel.gameObject.SetActive(false);
            if (InspectorHint != null) InspectorHint.transform.parent.gameObject.SetActive(false);
        }

        private void UpdateInspector(MatchState state, int player)
        {
            if (InspectorPanel == null) return;
            if (!state.Running || state.Finished) { ClearInspection(); return; }

            var manager = world.EntityManager;
            if (inspectedRobot != Entity.Null && (!manager.Exists(inspectedRobot)
                || !manager.HasComponent<RobotIdentity>(inspectedRobot)
                || manager.GetComponentData<RobotIdentity>(inspectedRobot).Player != player))
                ClearInspection();

            if (inspectedRobot != Entity.Null && Time.unscaledTime >= nextInspection)
            {
                nextInspection = Time.unscaledTime + 0.1f;
                if (inspectorReader.TryRead(manager, inspectedRobot, world.Time.ElapsedTime, out inspectorDetails))
                    PresentInspection();
                else ClearInspection();
            }
            LayoutInspector();
        }

        private void PresentInspection()
        {
            var details = inspectorDetails;
            InspectorPanel.Title.text = details.Title;
            InspectorPanel.Command.text = details.Command;
            InspectorPanel.Status.text = details.Status;
            InspectorPanel.LastResult.text = details.LastResult;
            InspectorPanel.Variables.text = details.Variables;
            InspectorPanel.Help.interactable = details.BlockType != null;

            int slot = details.ProgramSlot;
            bool hasTab = slot >= 0 && slot < Editor.ProgramCount;
            InspectorPanel.Program.text = !details.HasProgram ? "Не назначена"
                : hasTab ? Editor.ProgramName(slot) : "Назначенная копия";
            string current = details.HasProgram && hasTab ? Editor.ProgramSnapshot(slot) : null;
            if (comparedAssignment != details.AssignedXml || comparedDocument != current)
            {
                comparedAssignment = details.AssignedXml;
                comparedDocument = current;
                inspectedProgramMatches = ProgramSnapshotIdentity.Matches(comparedAssignment, comparedDocument);
            }

            string notice = !details.HasProgram ? "Перетащи вкладку программы на этого робота."
                : !hasTab ? "Исходная вкладка удалена. Робот продолжает выполнять назначенную копию."
                : !inspectedProgramMatches ? "Программа в редакторе изменена. Перетащи её вкладку на робота повторно."
                : slot != Editor.SelectedProgramSlot ? $"Открой вкладку «{Editor.ProgramName(slot)}», чтобы увидеть текущий блок."
                : "Подсветка в редакторе показывает команду этого робота.";
            InspectorPanel.Notice.text = notice;
        }

        private string InspectedBlockId()
        {
            if (inspectorDetails == null || !inspectedProgramMatches || inspectorDetails.IsError
                || inspectorDetails.ProgramSlot != Editor.SelectedProgramSlot) return null;
            return inspectorDetails.SourceBlockId;
        }

        private void OpenInspectedCommandHelp()
        {
            if (inspectorDetails?.BlockType == null) return;
            CancelDeploymentDrag();
            GetComponent<BlockHelpController>()?.Open(inspectorDetails.BlockType);
        }
    }
}
