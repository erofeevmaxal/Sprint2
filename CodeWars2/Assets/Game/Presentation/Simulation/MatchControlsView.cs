using Sprint2.Match;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Presentation.Simulation
{
    public sealed class MatchControlsView : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public CanvasGroup EditorInput;
        public Button ReadyButton;
        public Button SurrenderButton;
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

        private void Start()
        {
            ReadyButton.onClick.AddListener(ToggleReady);
            SurrenderButton.onClick.AddListener(Surrender);
        }

        private void Surrender()
        {
            if (!Connect()) return;
            var state = matchQuery.GetSingleton<MatchState>();
            if (!state.Running) return;
            state.SurrenderRequested = true;
            world.EntityManager.SetComponentData(matchQuery.GetSingletonEntity(), state);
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
                ReadyButton.interactable = false;
                Status.text = "Подготовка симуляции…";
                Timer.text = "--:--";
                Editor.ShowExecutingBlock(null);
                ShowWarning(warning);
                return;
            }

            var state = matchQuery.GetSingleton<MatchState>();
            if (roundNumber != state.RoundNumber)
            {
                if (roundNumber != 0) GetComponent<ProgrammingMenu>().ShowSplit();
                Editor.ConfigureRound(state.RobotsPerPlayer, state.Accumulation);
                roundNumber = state.RoundNumber;
                validation = Editor.ValidatePrograms();
            }
            warning = validation.Warning(Editor.SelectedProgramSlot);
            SurrenderButton.gameObject.SetActive(state.Running);
            if (state.Finished) GetComponent<ProgrammingMenu>().ShowSimulation();
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            bool ready = player == 0 ? state.PlayerOneReady : state.PlayerTwoReady;
            bool editable = !ready && !state.Running && !state.Finished;
            EditorInput.interactable = EditorInput.blocksRaycasts = editable;
            Editor.SetEditingAllowed(editable);
            if (state.Running) warning = UpdateExecutionFeedback(player) ?? warning;
            else Editor.ShowExecutingBlock(null);
            ShowWarning(warning);

            var clock = world.EntityManager.GetComponentData<RoundClock>(matchQuery.GetSingletonEntity());
            int seconds = Mathf.CeilToInt(clock.Remaining);
            Timer.text = $"{seconds / 60:00}:{seconds % 60:00}";

            if (state.Finished) Status.text = "Раунд завершён · территория подсчитана";
            else if (state.Running) Status.text = "Симуляция";
            else Status.text = $"Раунд {state.RoundNumber} · " + (ready ? "Ожидаем соперника"
                : state.Accumulation ? $"Программа нового робота {state.RobotsPerPlayer}" : "Подготовь программы роботов");

            ReadyButton.GetComponentInChildren<Text>().text = state.Finished ? "Завершено" : state.Running ? "Запущено" : ready ? "Не готов" : "Готов";
            ReadyButton.interactable = !state.Running && !state.Finished && (ready || warning == null);
        }

        private void ToggleReady()
        {
            if (!Connect()) return;
            var state = matchQuery.GetSingleton<MatchState>();
            if (state.Running || state.Finished) return;
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            bool ready = player == 0 ? state.PlayerOneReady : state.PlayerTwoReady;

            if (!ready)
            {
                validation = Editor.ValidatePrograms();
                string warning = validation.Warning(Editor.SelectedProgramSlot);
                if (warning != null)
                {
                    ShowWarning(warning);
                    ReadyButton.interactable = false;
                    return;
                }

                using var entities = executorQuery.ToEntityArray(Allocator.Temp);
                foreach (var entity in entities)
                {
                    var executor = world.EntityManager.GetComponentData<ProgramExecutor>(entity);
                    if (executor.Player != player) continue;
                    if (state.Accumulation && executor.ProgramSlot < state.RobotsPerPlayer - 1) continue;
                    world.EntityManager.GetComponentObject<ProgramExecution>(entity)
                        .SetProgram(validation.Programs[executor.ProgramSlot]);
                }
            }

            if (player == 0) state.PlayerOneReady = !ready;
            else state.PlayerTwoReady = !ready;
            world.EntityManager.SetComponentData(matchQuery.GetSingletonEntity(), state);
        }

        private string UpdateExecutionFeedback(int player)
        {
            string warning = null;
            string blockId = null;
            using var entities = executorQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var executor = world.EntityManager.GetComponentData<ProgramExecutor>(entity);
                if (executor.Player != player) continue;

                var execution = world.EntityManager.GetComponentObject<ProgramExecution>(entity);
                if (execution.Warning != null)
                    warning ??= $"Робот {executor.ProgramSlot + 1}: {execution.Warning}";
                else if (executor.ProgramSlot == Editor.SelectedProgramSlot)
                    blockId = execution.SourceBlockId;
            }

            Editor.ShowExecutingBlock(blockId);
            return warning;
        }

        private void ShowWarning(string warning)
        {
            WarningPanel.SetActive(warning != null);
            WarningText.text = warning ?? "";
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated)
            {
                matchQuery.Dispose();
                executorQuery.Dispose();
            }
            world = null;
        }
    }
}
