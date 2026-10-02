using Sprint2.Board;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Networking
{
    [DisableAutoCreation]
    public partial struct ClientJoinSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BoardSettings>();
        }

        public void OnUpdate(ref SystemState state)
        {
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (_, connection) in SystemAPI.Query<RefRO<NetworkId>>()
                         .WithNone<NetworkStreamInGame>().WithEntityAccess())
            {
                commands.AddComponent<NetworkStreamInGame>(connection);
                Entity request = commands.CreateEntity();
                commands.AddComponent<JoinGameRequest>(request);
                commands.AddComponent(request, new SendRpcCommandRequest { TargetConnection = connection });
            }

            commands.Playback(state.EntityManager);
        }
    }
}
