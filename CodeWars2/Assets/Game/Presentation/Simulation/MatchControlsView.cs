using Sprint2.Match;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Simulation
{
    public sealed class MatchControlsView : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public CanvasGroup EditorInput;
        public Button ReadyButton;
        public Text Status;
        public GameObject WarningPanel;
        public Text WarningText;

        private readonly ProgramValidation validation = new ProgramValidation();
        private World world;
        private EntityQuery matchQuery;
        private EntityQuery executorQuery;
        private float nextValidation;

        private void Start() => ReadyButton.onClick.AddListener(ToggleReady);

        private bool Connect()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return false;
            if (world != current)
            {
                Disconnect();
                world = current;
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState));
                executorQuery = world.EntityManager.CreateEntityQuery(typeof(ProgramExecutor), typeof(ProgramExecution));
            }
            return !matchQuery.IsEmptyIgnoreFilter;
        }

        private void Update()
        {
            if (!Editor.IsInitialized) return;
            if (Time.unscaledTime >= nextValidation)
            {
                validation.Update(Editor.CapturePrograms(), Editor.UnitButtons.Length);
                nextValidation = Time.unscaledTime + 0.3f;
            }

            string warning = validation.Warning();
            if (!Connect())
            {
                ReadyButton.interactable = false;
                Status.text = "Подготовка симуляции…";
                ShowWarning(warning);
                return;
            }

            var state = matchQuery.GetSingleton<MatchState>();
            bool ready = state.LocalPlayer == 0 ? state.PlayerOneReady : state.PlayerTwoReady;
            EditorInput.interactable = EditorInput.blocksRaycasts = !ready && !state.Running && !state.Finished;
            if (state.Running) warning = ExecutionWarning(state.LocalPlayer) ?? warning;
            ShowWarning(warning);

            if (state.Finished) Status.text = "Раунд завершён · территория подсчитана";
            else if (state.Running)
            {
                var clock = world.EntityManager.GetComponentData<RoundClock>(matchQuery.GetSingletonEntity());
                int seconds = Mathf.CeilToInt(clock.Remaining);
                Status.text = $"Симуляция · {seconds / 60:00}:{seconds % 60:00}";
            }
            else Status.text = ready ? "Ожидаем готовность соперника" : "Подготовь программы своих роботов";

            ReadyButton.GetComponentInChildren<Text>().text = state.Finished ? "Завершено" : state.Running ? "Запущено" : ready ? "Не готов" : "Готов";
            ReadyButton.interactable = !state.Running && !state.Finished && (ready || warning == null);
        }

        private void ToggleReady()
        {
            if (!Connect()) return;
            var state = matchQuery.GetSingleton<MatchState>();
            if (state.Running || state.Finished) return;
            bool ready = state.LocalPlayer == 0 ? state.PlayerOneReady : state.PlayerTwoReady;

            if (!ready)
            {
                validation.Update(Editor.CapturePrograms(), Editor.UnitButtons.Length);
                if (validation.Warning() != null) return;

                using var entities = executorQuery.ToEntityArray(Allocator.Temp);
                foreach (var entity in entities)
                {
                    var executor = world.EntityManager.GetComponentData<ProgramExecutor>(entity);
                    if (executor.Player != state.LocalPlayer) continue;
                    world.EntityManager.GetComponentObject<ProgramExecution>(entity)
                        .SetProgram(validation.Programs[executor.ProgramSlot]);
                }
            }

            if (state.LocalPlayer == 0) state.PlayerOneReady = !ready;
            else state.PlayerTwoReady = !ready;
            world.EntityManager.SetComponentData(matchQuery.GetSingletonEntity(), state);
        }

        private string ExecutionWarning(int player)
        {
            using var entities = executorQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var executor = world.EntityManager.GetComponentData<ProgramExecutor>(entity);
                if (executor.Player != player) continue;
                string warning = world.EntityManager.GetComponentObject<ProgramExecution>(entity).Warning;
                if (warning != null) return $"Робот {executor.ProgramSlot + 1}: {warning}";
            }
            return null;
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
