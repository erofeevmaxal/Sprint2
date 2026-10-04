using Sprint2.Lobby;
using Sprint2.Match;
using Sprint2.Units;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Programming
{
    [DisableAutoCreation]
    public partial struct ServerProgramSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (request, rpc, entity) in SystemAPI.Query<RefRO<SubmitProgramsRequest>,
                         RefRO<ReceiveRpcCommandRequest>>().WithEntityAccess())
            {
                commands.DestroyEntity(entity);
                var connection = rpc.ValueRO.SourceConnection;
                if (match.Phase != MatchPhase.Programming || request.ValueRO.Round != match.Round ||
                    !state.EntityManager.HasComponent<LobbyMember>(connection)) continue;

                string[] programs = request.ValueRO.Programs.ToString().Split('|');
                if (programs.Length != 3) continue;
                bool valid = true;
                foreach (string code in programs)
                {
                    if (code.Length > 256) valid = false;
                    foreach (char command in code)
                        if (command != 'F' && command != 'L' && command != 'R' && command != 'W') valid = false;
                }
                if (!valid) continue;

                int owner = state.EntityManager.GetComponentData<NetworkId>(connection).Value;
                foreach (var (unit, program) in SystemAPI.Query<RefRO<UnitState>, RefRW<UnitProgram>>())
                    if (unit.ValueRO.Owner == owner && unit.ValueRO.Index >= 0)
                        program.ValueRW.Code = new FixedString512Bytes(programs[unit.ValueRO.Index]);

                // Applying the programs and readiness together prevents starting with stale code.
                var member = state.EntityManager.GetComponentData<LobbyMember>(connection);
                byte bit = (byte)(1 << member.Slot);
                match.ReadyMask = request.ValueRO.Ready ? (byte)(match.ReadyMask | bit) : (byte)(match.ReadyMask & ~bit);
            }

            SystemAPI.SetSingleton(match);
            commands.Playback(state.EntityManager);
        }
    }
}
