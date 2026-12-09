using Sprint2.Match;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public CanvasGroup EditorInput;
        public Text Status;
        public Text Timer;
        public GameObject WarningPanel;
        public Text WarningText;

        private ProgramValidation validation;
        private World world;
        private EntityQuery matchQuery;
        private EntityQuery executorQuery;
        private float nextValidation;
        private int roundNumber;

        private void Awake()
        {
            Editor.ProgramDeleted += RemoveProgram;
            InitializeInspector();
        }

        private void RemoveProgram(int slot)
        {
            draggingProgram = -1;
            if (Connect())
                world.GetExistingSystemManaged<DeploymentSystem>().RemoveProgram(
                    matchQuery.GetSingleton<LocalMatchSettings>().Player, slot);
        }

        private bool Connect()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return false;
            if (world != current)
            {
                Disconnect();
                world = current;
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings));
                executorQuery = world.EntityManager.CreateEntityQuery(typeof(ProgramExecutor), typeof(ProgramExecution));
            }
            return !matchQuery.IsEmptyIgnoreFilter;
        }

        private void LateUpdate()
        {
            if (!Editor.IsInitialized) return;
            UpdateDeployment();
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            bool released = (mouse != null && mouse.leftButton.wasReleasedThisFrame)
                || (keyboard != null && keyboard.anyKey.wasReleasedThisFrame);
            if (validation == null || released || (Time.unscaledTime >= nextValidation && (mouse == null || !mouse.leftButton.isPressed)))
            {
                validation = Editor.ValidatePrograms();
                nextValidation = Time.unscaledTime + 0.3f;
            }

            string warning = validation.Warning(Editor.SelectedProgramSlot);
            if (!Connect())
            {
                ClearInspection();
                Status.text = "Подготовка симуляции…";
                Timer.text = "--:--";
                Editor.ShowExecutingBlock(null);
                ShowWarning(warning);
                return;
            }

            var state = matchQuery.GetSingleton<MatchState>();
            if (roundNumber != state.RoundNumber)
            {
                ClearInspection();
                if (roundNumber != 0) GetComponent<ProgrammingMenu>().ShowSplit();
                roundNumber = state.RoundNumber;
                validation = Editor.ValidatePrograms();
            }
            warning = validation.Warning(Editor.SelectedProgramSlot);
            if (state.Finished) GetComponent<ProgrammingMenu>().ShowSimulation();
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            bool editable = !state.Finished;
            EditorInput.interactable = EditorInput.blocksRaycasts = editable;
            Editor.SetEditingAllowed(editable);
            UpdateInspector(state, player);
            if (state.Running) warning = UpdateExecutionFeedback(player) ?? warning;
            else Editor.ShowExecutingBlock(null);
            ShowWarning(warning);

            var clock = world.EntityManager.GetComponentData<RoundClock>(matchQuery.GetSingletonEntity());
            int seconds = Mathf.CeilToInt(clock.Remaining);
            Timer.text = $"{seconds / 60:00}:{seconds % 60:00}";

            if (state.Finished) Status.text = "Раунд завершён · территория подсчитана";
            else if (state.Running) Status.text = "Симуляция";
            else Status.text = "Подготовка симуляции…";
        }

        private string UpdateExecutionFeedback(int player)
        {
            string warning = null;
            using var entities = executorQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var executor = world.EntityManager.GetComponentData<ProgramExecutor>(entity);
                if (executor.Player != player) continue;

                var execution = world.EntityManager.GetComponentObject<ProgramExecution>(entity);
                if (execution.Warning != null)
                {
                    string message = world.EntityManager.HasComponent<RobotIdentity>(entity)
                        ? $"Робот {world.EntityManager.GetComponentData<RobotIdentity>(entity).Slot + 1}: {execution.Warning}"
                        : execution.Warning;
                    if (entity == inspectedRobot) { warning = message; break; }
                    warning ??= message;
                }
            }

            Editor.ShowExecutingBlock(InspectedBlockId());
            return warning;
        }

        private void ShowWarning(string warning)
        {
            WarningPanel.SetActive(warning != null);
            WarningText.text = warning ?? "";
        }

        private void OnDestroy()
        {
            Editor.ProgramDeleted -= RemoveProgram;
            DisposeInspector();
            Disconnect();
        }

        private void Disconnect()
        {
            ClearInspection();
            if (world != null && world.IsCreated)
            {
                matchQuery.Dispose();
                executorQuery.Dispose();
            }
            world = null;
        }
    }
}
