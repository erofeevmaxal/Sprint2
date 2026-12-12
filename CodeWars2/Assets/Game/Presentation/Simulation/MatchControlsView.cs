using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Unity.Transforms;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView : MonoBehaviour
    {
        public RuleEditor Editor;
        private World world;
        private EntityQuery matchQuery;

        private void Awake() => Editor.ProgramDeleted += RemoveProgram;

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
                programTargets = world.EntityManager.CreateEntityQuery(typeof(ProgramExecutor),
                    typeof(RobotIdentity), typeof(LocalTransform));
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings));
            }
            return !matchQuery.IsEmptyIgnoreFilter;
        }

        private void LateUpdate()
        {
            bool finished = Connect() && matchQuery.GetSingleton<MatchState>().Finished;
            if (Editor.gameObject.activeSelf == finished)
            {
                EndDrag();
                Editor.gameObject.SetActive(!finished);
            }
            if (!finished) UpdateDeployment();
        }

        private void OnDestroy()
        {
            Editor.ProgramDeleted -= RemoveProgram;
            Disconnect();
        }

        private void Disconnect()
        {
            if (world != null && world.IsCreated)
            {
                matchQuery.Dispose();
                programTargets.Dispose();
            }
            assignedProgram = null;
            world = null;
        }
    }
}
