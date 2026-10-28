using System;
using Sprint2.Lobby;
using Sprint2.Practice;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial struct ServerMatchSystem : ISystem
    {
        private MatchState lastSent;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<MatchState>();
            state.RequireForUpdate<LobbyState>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            var lobby = SystemAPI.GetSingleton<LobbyState>();
            bool practice = SystemAPI.GetSingleton<PracticeOpponent>().Enabled;
            double now = SystemAPI.Time.ElapsedTime;
            if (match.Round == 0 && lobby.Phase == MatchPhase.Programming)
            {
                match.Round = 1;
                BeginPhase(ref match, MatchPhase.Programming, now);
            }

            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (request, rpc, entity) in SystemAPI.Query<RefRO<RoundActionRequest>,
                         RefRO<ReceiveRpcCommandRequest>>().WithEntityAccess())
            {
                commands.DestroyEntity(entity);
                var action = request.ValueRO;
                Entity connection = rpc.ValueRO.SourceConnection;
                if (!state.EntityManager.HasComponent<NetworkId>(connection) ||
                    !state.EntityManager.HasComponent<LobbyMember>(connection) ||
                    action.Round != match.Round || action.Phase != match.Phase) continue;

                int slot = state.EntityManager.GetComponentData<LobbyMember>(connection).Slot;
                byte bit = (byte)(1 << slot);
                if (match.Phase == MatchPhase.Programming && action.Action == RoundAction.Ready)
                    match.ReadyMask = action.Ready ? (byte)(match.ReadyMask | bit) : (byte)(match.ReadyMask & ~bit);
                else if (match.Phase == MatchPhase.Simulation && action.Action == RoundAction.Surrender)
                    BeginPhase(ref match, MatchPhase.RoundResult, now);
                else if (match.Phase == MatchPhase.RoundResult && action.Action == RoundAction.Continue)
                    match.ReadyMask |= bit;
            }

            ReadyOpponent(ref match, practice);

            bool bothPresent = lobby.FirstPlayerId != 0 && lobby.SecondPlayerId != 0;
            if (match.Phase == MatchPhase.Programming &&
                ((bothPresent && match.ReadyMask == 3) || now >= match.Deadline))
                BeginPhase(ref match, MatchPhase.Simulation, now);
            else if (match.Phase == MatchPhase.Simulation && now >= match.Deadline)
                BeginPhase(ref match, MatchPhase.RoundResult, now);
            else if (match.Phase == MatchPhase.RoundResult && bothPresent && match.ReadyMask == 3)
            {
                if (match.Round == MatchState.RoundCount)
                    BeginPhase(ref match, MatchPhase.Finished, now);
                else
                {
                    match.Round++;
                    match.FlagCaptured = false;
                    BeginPhase(ref match, MatchPhase.Programming, now);
                }
            }

            ReadyOpponent(ref match, practice);

            match.RemainingSeconds = match.Phase == MatchPhase.Programming || match.Phase == MatchPhase.Simulation
                ? Math.Max(0, (int)Math.Ceiling(match.Deadline - now)) : 0;
            if (match.Round > 0) lobby.Phase = match.Phase;
            SystemAPI.SetSingleton(lobby);
            SystemAPI.SetSingleton(match);

            if (!match.Equals(lastSent))
            {
                foreach (var (_, connection) in SystemAPI.Query<RefRO<LobbyMember>>()
                             .WithAll<NetworkId>().WithEntityAccess())
                {
                    Entity entity = commands.CreateEntity();
                    commands.AddComponent(entity, new MatchSnapshot
                    {
                        Phase = match.Phase, Round = match.Round, ReadyMask = match.ReadyMask,
                        RemainingSeconds = match.RemainingSeconds, FlagCaptured = match.FlagCaptured
                    });
                    commands.AddComponent(entity, new SendRpcCommandRequest { TargetConnection = connection });
                }
                lastSent = match;
            }
            commands.Playback(state.EntityManager);
        }

        private static void ReadyOpponent(ref MatchState match, bool practice)
        {
            if (practice && (match.Phase == MatchPhase.Programming || match.Phase == MatchPhase.RoundResult))
                match.ReadyMask |= 2;
        }

        private static void BeginPhase(ref MatchState match, MatchPhase phase, double now)
        {
            match.Phase = phase;
            match.ReadyMask = 0;
            match.Deadline = now + (phase == MatchPhase.Programming ? MatchState.ProgrammingSeconds :
                phase == MatchPhase.Simulation ? MatchState.SimulationSeconds : 0);
        }
    }
}
