using System.Collections.Generic;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Simulation
{
    public sealed class SimulationControls : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public Button RunButton;
        public Button ResetButton;
        public Text Feedback;

        private World world;
        private EntityManager entityManager;
        private EntityQuery robotQuery;
        private string errorMessage;

        private void Start()
        {
            world = World.DefaultGameObjectInjectionWorld;
            entityManager = world.EntityManager;
            robotQuery = entityManager.CreateEntityQuery(
                typeof(RobotIdentity),
                typeof(ProgramExecution),
                typeof(ProgramRequest),
                typeof(ForwardInstruction));

            RunButton.onClick.AddListener(StartSimulation);
            ResetButton.onClick.AddListener(RequestReset);
        }

        private void Update()
        {
            if (world == null || !world.IsCreated)
                return;

            bool isRunning = false;
            bool isBlocked = false;
            using var executions = robotQuery.ToComponentDataArray<ProgramExecution>(Allocator.Temp);

            foreach (var execution in executions)
            {
                isRunning |= execution.Result == ProgramResult.Running;
                isBlocked |= execution.Result == ProgramResult.WallBlocked;
            }

            bool hasRobots = executions.Length > 0;
            RunButton.interactable = hasRobots && !isRunning;
            ResetButton.interactable = hasRobots;
            Feedback.text = GetStatusMessage(hasRobots, isRunning, isBlocked);
        }

        private string GetStatusMessage(bool hasRobots, bool isRunning, bool isBlocked)
        {
            if (errorMessage != null)
                return errorMessage;

            if (!hasRobots)
                return "Загрузка роботов…";

            if (isRunning)
                return "Программа выполняется…";

            if (isBlocked)
                return "Робот упёрся в стену.";

            return "";
        }

        private void StartSimulation()
        {
            string[] documents = Editor.ExportPrograms();
            using var robotEntities = robotQuery.ToEntityArray(Allocator.Temp);

            if (!TryCompilePrograms(robotEntities, documents, out var programs))
                return;

            int instructionCount = SendPrograms(robotEntities, programs);
            errorMessage = null;

            if (instructionCount == 0)
                errorMessage = "Соедини «Старт» с «Вперёд на клетку» или нажми «Пример».";
        }

        private bool TryCompilePrograms(NativeArray<Entity> robotEntities, string[] documents,
            out List<FixedString128Bytes>[] programs)
        {
            programs = new List<FixedString128Bytes>[documents.Length];

            foreach (var entity in robotEntities)
            {
                int programIndex = entityManager.GetComponentData<RobotIdentity>(entity).ProgramSlot;
                if (programs[programIndex] != null)
                    continue;

                if (!ForwardProgramCompiler.TryCompile(documents[programIndex], out var instructions, out var message))
                {
                    errorMessage = $"Программа {programIndex + 1}: {message}";
                    return false;
                }

                programs[programIndex] = instructions;
            }

            return true;
        }

        private int SendPrograms(NativeArray<Entity> robotEntities, List<FixedString128Bytes>[] programs)
        {
            int instructionCount = 0;

            foreach (var entity in robotEntities)
            {
                int programIndex = entityManager.GetComponentData<RobotIdentity>(entity).ProgramSlot;
                var instructions = entityManager.GetBuffer<ForwardInstruction>(entity);
                instructions.Clear();

                foreach (var blockId in programs[programIndex])
                    instructions.Add(new ForwardInstruction { SourceBlockId = blockId });

                instructionCount += instructions.Length;
                entityManager.SetComponentData(entity, new ProgramRequest { Start = true });
            }

            return instructionCount;
        }

        private void RequestReset()
        {
            using var robotEntities = robotQuery.ToEntityArray(Allocator.Temp);

            foreach (var entity in robotEntities)
                entityManager.SetComponentData(entity, new ProgramRequest { Reset = true });

            errorMessage = null;
        }

        private void OnDestroy()
        {
            if (world != null && world.IsCreated)
                robotQuery.Dispose();
        }
    }
}
