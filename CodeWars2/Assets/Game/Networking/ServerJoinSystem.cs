using Sprint2.Board;
using Sprint2.Players;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Networking
{
    [DisableAutoCreation]
    public partial struct ServerJoinSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BoardSettings>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var settings = SystemAPI.GetSingleton<BoardSettings>();
            int occupied = 0;
            foreach (var player in SystemAPI.Query<RefRO<SquarePatrol>>())
                occupied |= 1 << player.ValueRO.Slot;

            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (request, requestEntity) in SystemAPI.Query<RefRO<ReceiveRpcCommandRequest>>()
                         .WithAll<JoinGameRequest>().WithEntityAccess())
            {
                Entity connection = request.ValueRO.SourceConnection;
                commands.DestroyEntity(requestEntity);

                if (!state.EntityManager.HasComponent<NetworkId>(connection) ||
                    state.EntityManager.HasComponent<NetworkStreamInGame>(connection))
                    continue;

                int slot = 0;
                while (slot < BoardLayout.Capacity && (occupied & (1 << slot)) != 0) slot++;
                if (slot == BoardLayout.Capacity)
                {
                    commands.AddComponent(connection, new NetworkStreamRequestDisconnect());
                    continue;
                }

                occupied |= 1 << slot;
                int owner = state.EntityManager.GetComponentData<NetworkId>(connection).Value;
                float3 origin = BoardLayout.Origin(slot, settings.TileStep);
                Entity player = commands.Instantiate(settings.PlayerPrefab);
                commands.SetComponent(player, new GhostOwner { NetworkId = owner });
                var transform = state.EntityManager.GetComponentData<LocalTransform>(settings.PlayerPrefab);
                transform.Position = origin;
                commands.SetComponent(player, transform);
                commands.SetComponent(player, new SquarePatrol
                {
                    Slot = slot,
                    Origin = origin,
                    Side = (BoardLayout.RouteTiles - 1) * settings.TileStep,
                    Speed = settings.Speed
                });

                Color color = Color.HSVToRGB(math.frac(slot * 0.618034f + 0.08f), 0.65f, 1f);
                commands.SetComponent(player, new PlayerColor { Value = new float4(color.r, color.g, color.b, 1) });
                commands.AddComponent<NetworkStreamInGame>(connection);
                commands.AppendToBuffer(connection, new LinkedEntityGroup { Value = player });
                Debug.Log($"Player {owner} joined, slot {slot + 1}.");
            }

            commands.Playback(state.EntityManager);
        }
    }
}
