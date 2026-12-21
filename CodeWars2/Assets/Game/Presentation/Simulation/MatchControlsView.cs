using Sprint2.Match;
using Sprint2.Presentation.Audio;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.WorldObjects.Combat;
using Unity.Transforms;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView : MonoBehaviour
    {
        public RuleEditor Editor;
        public Material HudMaterial;
        private CodingPhase coding;
        private World world;
        private EntityQuery matchQuery;

        private MatchSounds sounds;
        private int assignedSlot;

        private static bool CanControl(int localPlayer, int player) =>
            localPlayer == player || SoloSession.ControlsBothTeams;

        private void Awake()
        {
            sounds = GetComponent<MatchSounds>();
            Editor.ButtonClicked += sounds.ClickButton;
            Editor.HintShown += sounds.PlayHint;
            Editor.BlockPlaced += sounds.PlaceBlock;
            Editor.MarkerDeleted += sounds.RemoveMarker;
            Editor.ProgramDeleted += RemoveProgram;
            Editor.UpdateRequested += UpdatePrograms;
        }

        private void RemoveProgram(int slot)
        {
            draggingProgram = -1;
            if (!Connect()) return;
            var deployment = world.GetExistingSystemManaged<DeploymentSystem>();
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            if (Multiplayer.LanSession.Client)
            {
                Multiplayer.LanSession.Exchange.Submit(new Multiplayer.PlayerOrder
                    { Action = Multiplayer.ActionType.Remove, Slot = slot });
                return;
            }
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
                healthQuery = world.EntityManager.CreateEntityQuery(typeof(CombatHealth), typeof(LocalTransform));
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings),
                    typeof(ArenaEvents), typeof(RoundClock));
            }
            return !matchQuery.IsEmptyIgnoreFilter;
        }

        private void LateUpdate()
        {
            bool connected = Connect();
            double elapsed = 0;
            objectiveAge = ObjectiveDuration;
            if (connected && connectionError == null && Multiplayer.LanSession.Error == null)
            {
                sounds.PlayArena(matchQuery.GetSingleton<ArenaEvents>());
                var clock = matchQuery.GetSingleton<RoundClock>();
                elapsed = clock.Elapsed;
                coding = clock.Coding;
                var match = matchQuery.GetSingleton<MatchState>();
                bool playing = match.Running && !Training.TrainingSession.Active;
                sounds.Score(playing, coding);

                if (playing && match.RoundNumber == 1 && !SoloSession.ControlsBothTeams)
                    objectiveAge = (float)elapsed;
            }
            if (UpdateMatchMenu(connected)) return;
            bool finished = connected && matchQuery.GetSingleton<MatchState>().Finished;
            if (Editor.gameObject.activeSelf == finished)
            {
                EndDrag();
                Editor.gameObject.SetActive(!finished);
            }
            if (!finished) UpdateDeployment();
            bool running = connected && matchQuery.GetSingleton<MatchState>().Running;
            Editor.ShowUpdate(running && HasOlderPrograms());
            if (!running || Training.TrainingSession.Active || objectiveAge < ObjectiveDuration) return;

            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            var players = world.EntityManager.GetBuffer<PlayerDeployment>(matchQuery.GetSingletonEntity(), true);
            bool deployed = players[player].NextSlot > 0 || SoloSession.ControlsBothTeams && players[1 - player].NextSlot > 0;
            int attacks = matchQuery.GetSingleton<ArenaEvents>().CompletedAttackPlayers;
            if (elapsed >= 60 && !coding.Active) Editor.QueueHint(RuleEditor.Tip.Gates);
            Editor.UpdateHints(deployed, SoloSession.ControlsBothTeams ? attacks != 0 : (attacks & (1 << player)) != 0);
        }

        private static void ResetWorld(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= ResetWorld;
            Composition.ProgrammingPreviewBootstrap.ResetLocalSession();
        }

        private void OnDestroy()
        {
            if (sounds != null)
            {
                Editor.ButtonClicked -= sounds.ClickButton;
                Editor.HintShown -= sounds.PlayHint;
                Editor.BlockPlaced -= sounds.PlaceBlock;
                Editor.MarkerDeleted -= sounds.RemoveMarker;
            }
            if (redPortraits != null)
                foreach (var portrait in redPortraits)
                    if (portrait) RenderTexture.ReleaseTemporary(portrait);
            Editor.ProgramDeleted -= RemoveProgram;
            Editor.UpdateRequested -= UpdatePrograms;
            Disconnect();
        }

        private void Disconnect()
        {
            if (world != null && world.IsCreated)
            {
                matchQuery.Dispose();
                programTargets.Dispose();
                healthQuery.Dispose();
            }
            robotHud.Clear();
            assignedProgram = null;
            world = null;
        }
    }
}
