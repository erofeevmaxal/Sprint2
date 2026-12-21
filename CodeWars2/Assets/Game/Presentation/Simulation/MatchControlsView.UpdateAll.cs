using Sprint2.Match;
using Sprint2.Multiplayer;
using Sprint2.Programming.Execution;
using Unity.Collections;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private bool HasOlderPrograms()
        {
            if (!Editor.UpdateCandidate(out int slot, out var version)) return false;
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            using var robots = programTargets.ToComponentDataArray<ProgramExecutor>(Allocator.Temp);
            foreach (var robot in robots)
                if (CanControl(player, robot.Player) && robot.NeedsUpdate(robot.Player, slot, version))
                    return true;
            return false;
        }

        private void UpdatePrograms(int slot)
        {
            if (!Connect() || !HasOlderPrograms()) return;
            var snapshot = Editor.Snapshot(slot);
            if (LanSession.Client)
                Editor.SendOrder(new PlayerOrder { Action = ActionType.UpdateAll, Slot = slot });
            else
            {
                var deployment = world.GetExistingSystemManaged<DeploymentSystem>();
                int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
                deployment.UpdateAll(player, slot, snapshot);
                if (SoloSession.ControlsBothTeams) deployment.UpdateAll(1 - player, slot, snapshot);
            }
            sounds.AssignProgram();
        }
    }
}
