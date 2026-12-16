using Sprint2.Match;
using Sprint2.Presentation.Audio;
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

        private MatchSounds sounds;

        private static bool CanControl(int localPlayer, int player) =>
            localPlayer == player || SoloSession.ControlsBothTeams;

        private void Awake()
        {
            sounds = GetComponent<MatchSounds>();
            Editor.ButtonClicked += sounds.ClickButton;
            Editor.BlockPlaced += sounds.PlaceBlock;
            Editor.MarkerDeleted += sounds.RemoveMarker;
            Editor.ProgramDeleted += RemoveProgram;
        }

        private void RemoveProgram(int slot)
        {
            draggingProgram = -1;
            if (!Connect()) return;
            var deployment = world.GetExistingSystemManaged<DeploymentSystem>();
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            deployment.RemoveProgram(player, slot);
            if (SoloSession.ControlsBothTeams) deployment.RemoveProgram(1 - player, slot);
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
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings),
                    typeof(ArenaEvents));
            }
            return !matchQuery.IsEmptyIgnoreFilter;
        }

        private void LateUpdate()
        {
            bool connected = Connect();
            if (connected) sounds.PlayArena(matchQuery.GetSingleton<ArenaEvents>());
            bool finished = connected && matchQuery.GetSingleton<MatchState>().Finished;
            if (Editor.gameObject.activeSelf == finished)
            {
                EndDrag();
                Editor.gameObject.SetActive(!finished);
            }
            if (!finished) UpdateDeployment();
        }

        private void OnDestroy()
        {
            if (sounds != null)
            {
                Editor.ButtonClicked -= sounds.ClickButton;
                Editor.BlockPlaced -= sounds.PlaceBlock;
                Editor.MarkerDeleted -= sounds.RemoveMarker;
            }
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
            robotHud.Clear();
            assignedProgram = null;
            world = null;
        }
    }
}
