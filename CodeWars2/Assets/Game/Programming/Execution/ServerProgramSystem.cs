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
                var decoded = new ProgramInstruction[3][];
                int programIndex = 0;
                foreach (string code in programs)
                {
                    if (!ProgramCodec.TryDecode(code, out decoded[programIndex++])) valid = false;
                }
                if (!valid) continue;

                int owner = state.EntityManager.GetComponentData<NetworkId>(connection).Value;
                foreach (var (unit, program, instructions) in SystemAPI.Query<RefRO<UnitState>, RefRW<UnitProgram>, DynamicBuffer<ProgramInstruction>>())
                    if (unit.ValueRO.Owner == owner && unit.ValueRO.Index >= 0 && unit.ValueRO.Index < 3)
                    {
                        int index = unit.ValueRO.Index;
                        program.ValueRW.Code = new FixedString4096Bytes(programs[index]);
                        instructions.Clear();
                        foreach (var instruction in decoded[index]) instructions.Add(instruction);
                    }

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
