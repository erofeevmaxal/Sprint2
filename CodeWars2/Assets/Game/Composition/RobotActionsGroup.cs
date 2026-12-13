using Sprint2.Match;
using Unity.Entities;

namespace Sprint2.Composition
{
    [DisableAutoCreation]
    public partial class RobotActionsGroup : ComponentSystemGroup
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            EnableSystemSorting = false;
            RequireForUpdate<MatchState>();
        }

        protected override void OnUpdate()
        {
            if (!SystemAPI.GetSingleton<MatchState>().Running) return;
            if (SystemAPI.TryGetSingleton<PracticeRound>(out var practice) && !practice.Started) return;
            base.OnUpdate();
        }
    }
}
